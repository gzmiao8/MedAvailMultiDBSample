using System;
using System.Data;
using Npgsql;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). generate_mock_package_movement_xml returns a single result set and
    /// is read-only (uses table variables), so it is safe to call repeatedly
    /// against a shared database.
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
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "generate_mock_package_movement_xml";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", packagesPerLoadSlot));

            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,     // ExecuteReader always yields a reader
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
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
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "generate_mock_package_movement_xml";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", packagesPerLoadSlot));

            var table = new DataTable();
            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(table);

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,     // Fill always produces a table
                FieldCount = table.Columns.Count,
                RowCount = table.Rows.Count
            };
        }

        /// <summary>
        /// Calls the proc via raw SQL (SELECT * FROM function call) rather than
        /// CommandType.StoredProcedure.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            // Note: CommandType stays Text (the default) — deliberately not StoredProcedure.
            cmd.CommandText =
                "SELECT * FROM generate_mock_package_movement_xml(@MedCenterSerialNumber, @NumberOfPackagesPerLoadSlot);";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", packagesPerLoadSlot));

            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = reader.HasRows,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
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
