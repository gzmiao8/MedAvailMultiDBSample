using System;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF Core invocation of the result-set-returning procedure
    /// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
    /// The PostgreSQL target is a PROCEDURE with an INOUT REFCURSOR parameter;
    /// it must be called via CALL inside a transaction, then the cursor is fetched.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            var conn = (NpgsqlConnection)ctx.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
                conn.Open();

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

                var info = new StoredProcResultInfo
                {
                    ReturnedResultSet = true,
                    FieldCount = reader.FieldCount
                };
                while (reader.Read()) info.RowCount++;
                return info;
            }
            finally
            {
                tx.Rollback();
            }
        }
    }
}
