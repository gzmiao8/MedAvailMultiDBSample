using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). medavaildb_dbo.generatemockpackagemovementxml is a PostgreSQL PROCEDURE
    /// with an INOUT REFCURSOR parameter; it must be called via CALL inside a
    /// transaction, then the cursor is fetched to read the result rows.
    /// </summary>
    public sealed class AdoResultSetProcRepository : AdoRepositoryBase
    {
        public AdoResultSetProcRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var callCmd = conn.CreateCommand();
                callCmd.Transaction = tx;
                callCmd.CommandText = "CALL medavaildb_dbo.generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
                callCmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
                callCmd.Parameters.Add(new NpgsqlParameter("p_numberofpackagesperloadslot", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });
                callCmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = "result_cursor"
                });
                callCmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
                using var reader = fetchCmd.ExecuteReader();
                var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = reader.FieldCount };
                while (reader.Read()) info.RowCount++;
                return info;
            }
            finally { tx.Rollback(); }
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via NpgsqlDataReader-based
        /// materialization (replaces the classic SqlDataAdapter.Fill pattern).
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var callCmd = conn.CreateCommand();
                callCmd.Transaction = tx;
                callCmd.CommandText = "CALL medavaildb_dbo.generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
                callCmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
                callCmd.Parameters.Add(new NpgsqlParameter("p_numberofpackagesperloadslot", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });
                callCmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = "result_cursor"
                });
                callCmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
                using var reader = fetchCmd.ExecuteReader();
                var table = new System.Data.DataTable();
                table.Load(reader);
                return new StoredProcResultInfo
                {
                    ReturnedResultSet = true,
                    FieldCount = table.Columns.Count,
                    RowCount = table.Rows.Count
                };
            }
            finally { tx.Rollback(); }
        }

        /// <summary>
        /// Calls the proc via CALL text (CommandType.Text). Uses the same
        /// CALL + transaction + FETCH pattern as the other overloads.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var callCmd = conn.CreateCommand();
                callCmd.Transaction = tx;
                callCmd.CommandText = "CALL medavaildb_dbo.generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
                callCmd.CommandTimeout = 60;
                callCmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
                callCmd.Parameters.Add(new NpgsqlParameter("p_numberofpackagesperloadslot", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });
                callCmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = "result_cursor"
                });
                callCmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
                using var reader = fetchCmd.ExecuteReader();
                var info = new StoredProcResultInfo
                {
                    ReturnedResultSet = reader.HasRows,
                    FieldCount = reader.FieldCount
                };
                while (reader.Read()) info.RowCount++;
                return info;
            }
            finally { tx.Rollback(); }
        }

        /// <summary>Returns any existing med center serial number, or null if none.</summary>
        public string? GetAnyMedCenterSerial()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT serial_number FROM medcenter WHERE serial_number IS NOT NULL LIMIT 1;";
            var result = cmd.ExecuteScalar();
            return result is null or DBNull ? null : result.ToString();
        }
    }
}
