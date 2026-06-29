using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// GenerateMockPackageMovementXML (MedAvailDB / Core). In PostgreSQL this is a
/// procedure with a REFCURSOR OUT parameter. The call opens a transaction,
/// executes the CALL via the underlying NpgsqlConnection, then fetches from the
/// refcursor explicitly.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();

        var conn = (NpgsqlConnection)ctx.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();
        using var tx = conn.BeginTransaction();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandType = System.Data.CommandType.StoredProcedure;
        cmd.CommandText = "GenerateMockPackageMovementXML";
        cmd.Parameters.Add(new NpgsqlParameter("MedCenterSerialNumber", medCenterSerialNumber));
        cmd.Parameters.Add(new NpgsqlParameter("NumberOfPackagesPerLoadSlot", packagesPerLoadSlot));
        cmd.ExecuteNonQuery();

        // Fetch from the refcursor returned by the procedure.
        cmd.CommandType = System.Data.CommandType.Text;
        cmd.CommandText = "FETCH ALL FROM \"ref\"";
        cmd.Parameters.Clear();
        using var reader = cmd.ExecuteReader();
        var rowCount = 0;
        var fieldCount = reader.FieldCount;
        while (reader.Read()) rowCount++;
        tx.Commit();

        return new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = fieldCount, RowCount = rowCount };
    }
}
