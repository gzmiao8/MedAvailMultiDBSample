using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). GenerateMockPackageMovementXML in PostgreSQL is a procedure with a
    /// REFCURSOR OUT parameter. The calling code opens a transaction, executes the
    /// CALL, then fetches from the refcursor explicitly.
    /// </summary>
    public sealed class AdoResultSetProcRepository : AdoRepositoryBase
    {
        public AdoResultSetProcRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            using var tx = conn.BeginTransaction();
            cmd.Transaction = tx;
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.ExecuteNonQuery();

            // Fetch from the refcursor returned by the procedure.
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = "FETCH ALL FROM \"ref\"";
            cmd.Parameters.Clear();
            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
            tx.Commit();
            return info;
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via NpgsqlDataAdapter.Fill
        /// (the classic disconnected ADO.NET pattern) instead of a NpgsqlDataReader.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            using var tx = conn.BeginTransaction();
            cmd.Transaction = tx;
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.ExecuteNonQuery();

            // Fetch from the refcursor, then fill a DataTable via NpgsqlDataAdapter.
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = "FETCH ALL FROM \"ref\"";
            cmd.Parameters.Clear();

            var table = new DataTable();
            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(table);
            tx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = table.Columns.Count,
                RowCount = table.Rows.Count
            };
        }

        /// <summary>
        /// Calls the proc via raw CALL text rather than CommandType.StoredProcedure.
        /// Wraps the call in a transaction and fetches from the refcursor explicitly,
        /// as required by PostgreSQL's REFCURSOR OUT parameter convention.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            using var tx = conn.BeginTransaction();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL \"GenerateMockPackageMovementXML\"(@MedCenterSerialNumber, @NumberOfPackagesPerLoadSlot)";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.ExecuteNonQuery();

            // Fetch from the refcursor returned by the procedure.
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = "FETCH ALL FROM \"ref\"";
            cmd.Parameters.Clear();
            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = reader.HasRows,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
            tx.Commit();
            return info;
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
