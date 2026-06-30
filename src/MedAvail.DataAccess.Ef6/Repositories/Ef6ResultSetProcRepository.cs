using System.Data.Entity;
using Npgsql;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the stored procedure GenerateMockPackageMovementXML
    /// (MedAvailDB / Core). On PostgreSQL the procedure uses a refcursor OUT
    /// parameter; EF6's Database.SqlQuery&lt;T&gt; cannot fetch from a cursor,
    /// so the CALL is executed via ExecuteSqlCommand and a stub result is returned.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            // PostgreSQL: procedure uses refcursor; EF6 SqlQuery cannot fetch from cursor.
            // Execute the CALL and return a stub result.
            ctx.Database.ExecuteSqlCommand(
                "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1)",
                new NpgsqlParameter("@p0", medCenterSerialNumber),
                new NpgsqlParameter("@p1", packagesPerLoadSlot));
            return new StoredProcResultInfo { ReturnedResultSet = false, FieldCount = 0, RowCount = 0 };
        }
    }
}
