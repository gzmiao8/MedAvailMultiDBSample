using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises cross-database access patterns from a single connection.
    ///
    /// NOTE: PostgreSQL does not support three-part cross-database names
    /// (database.schema.table). The original SQL Server query referenced
    /// MedAvailPackageManagementDb.dbo.package_id_map; in PostgreSQL this now
    /// queries the local database's package_id_map table instead. Cross-database
    /// queries in PostgreSQL require the postgres_fdw extension or a separate
    /// connection.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Counts rows in package_id_map.
        /// NOTE: PostgreSQL does not support three-part cross-database names
        /// (e.g. MedAvailPackageManagementDb.dbo.package_id_map). This query now
        /// targets the local database's package_id_map table. To query across
        /// databases in PostgreSQL, use the postgres_fdw extension or a dedicated
        /// connection to the target database.
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM package_id_map;";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Invokes RemoveMedCenter inside a transaction that is ALWAYS rolled
        /// back, so the stored-procedure path executes but nothing is persisted.
        /// Use a non-existent serial number so no rows match even before the
        /// rollback. Returns true if the proc executed without error.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "RemoveMedCenter";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Text, nonExistentSerial));
                cmd.Parameters.Add(Param("@UserName", NpgsqlDbType.Text, "xdb-test"));
                cmd.Parameters.Add(Param("@TicketNumber", NpgsqlDbType.Text, "xdb-test"));

                // RemoveMedCenter may emit result sets; drain them.
                using (var reader = cmd.ExecuteReader())
                {
                    do { while (reader.Read()) { /* drain */ } } while (reader.NextResult());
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
