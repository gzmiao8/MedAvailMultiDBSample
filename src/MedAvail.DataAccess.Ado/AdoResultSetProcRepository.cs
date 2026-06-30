using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a stored procedure in MedAvailDB (Core).
    /// GenerateMockPackageMovementXML is called via CommandType.StoredProcedure
    /// or via a raw CALL statement. On PostgreSQL the procedure uses a refcursor
    /// OUT parameter; the CALL form executes the procedure and returns a stub
    /// result since EF/ADO cannot auto-dereference the cursor in the text path.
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
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));

            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,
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
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));

            var table = new DataTable();
            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(table);

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = table.Columns.Count,
                RowCount = table.Rows.Count
            };
        }

        /// <summary>
        /// Calls the proc via raw CALL text rather than CommandType.StoredProcedure.
        /// On PostgreSQL the procedure uses a refcursor OUT parameter; CALL does not
        /// return a result set directly, so the method executes with ExecuteNonQuery
        /// and returns a stub result.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            // Note: CommandType stays Text (the default) — deliberately not StoredProcedure.
            cmd.CommandText =
                "CALL \"GenerateMockPackageMovementXML\"(@MedCenterSerialNumber, @NumberOfPackagesPerLoadSlot);";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Varchar, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));

            cmd.ExecuteNonQuery();
            return new StoredProcResultInfo { ReturnedResultSet = false, FieldCount = 0, RowCount = 0 };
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
