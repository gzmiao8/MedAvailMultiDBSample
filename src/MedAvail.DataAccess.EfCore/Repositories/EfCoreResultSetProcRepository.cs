using Npgsql;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the stored procedure GenerateMockPackageMovementXML
/// (MedAvailDB / Core). On PostgreSQL the procedure uses a refcursor OUT
/// parameter; SqlQueryRaw&lt;T&gt; cannot fetch from a cursor, so the CALL is
/// executed via ExecuteSqlRaw and a stub result is returned.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();
        // PostgreSQL: procedure uses refcursor; execute CALL and return stub result.
        ctx.Database.ExecuteSqlRaw(
            "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1)",
            new NpgsqlParameter("@p0", medCenterSerialNumber),
            new NpgsqlParameter("@p1", packagesPerLoadSlot));
        return new StoredProcResultInfo { ReturnedResultSet = false, FieldCount = 0, RowCount = 0 };
    }
}
