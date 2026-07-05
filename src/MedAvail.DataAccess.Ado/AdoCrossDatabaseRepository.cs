using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a query against package_id_map in the current (Core) database, and
    ///   - a stored procedure (medavaildb_dbo.removemedcenter) that is a
    ///     PostgreSQL PROCEDURE with an INOUT REFCURSOR parameter.
    ///
    /// PostgreSQL does not support cross-database queries (no three-part names),
    /// so the cross-database count is replaced with a same-database query.
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Runs a read-only query against package_id_map in the Core database.
        /// (PostgreSQL does not support cross-database three-part names; the table
        /// is accessible in the current database's schema.)
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM package_id_map;";
            return (int)(long)cmd.ExecuteScalar()!;
        }

        /// <summary>
        /// Invokes medavaildb_dbo.removemedcenter inside a transaction that is ALWAYS
        /// rolled back, so the stored-procedure path executes but nothing is persisted.
        /// Use a non-existent serial number so no rows match even before the rollback.
        /// Returns true if the proc executed without error.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var callCmd = conn.CreateCommand();
                callCmd.Transaction = tx;
                callCmd.CommandText = "CALL medavaildb_dbo.removemedcenter(@p_medcenterserialnumber, @p_username, @p_ticketnumber, @p_result_cursor)";
                callCmd.CommandTimeout = 60;
                callCmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = nonExistentSerial });
                callCmd.Parameters.Add(new NpgsqlParameter("p_username", NpgsqlDbType.Citext) { Value = "xdb-test" });
                callCmd.Parameters.Add(new NpgsqlParameter("p_ticketnumber", NpgsqlDbType.Citext) { Value = "xdb-test" });
                callCmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = "result_cursor"
                });
                callCmd.ExecuteNonQuery();

                // Drain the result set from the cursor
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
                using (var reader = fetchCmd.ExecuteReader())
                {
                    while (reader.Read()) { /* drain */ }
                }

                return true;
            }
            finally
            {
                // Always roll back — this is a test of the code path, not a real delete.
                tx.Rollback();
            }
        }

        /// <summary>Generates a serial number that will not match any med center.</summary>
        public static string NewNonExistentSerial() => $"XDBTEST-{Guid.NewGuid():N}".Substring(0, 24);
    }
}
