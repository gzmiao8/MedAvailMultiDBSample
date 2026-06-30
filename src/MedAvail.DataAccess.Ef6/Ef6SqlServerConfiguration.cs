using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 DbConfiguration for PostgreSQL via EntityFramework6.Npgsql.
    /// Applied to every context in this assembly via the [DbConfigurationType] attribute.
    /// </summary>
    public sealed class Ef6PostgresConfiguration : DbConfiguration
    {
        public Ef6PostgresConfiguration()
        {
            SetProviderServices("Npgsql", NpgsqlServices.Instance);
            SetProviderFactory("Npgsql", NpgsqlFactory.Instance);
            SetDefaultConnectionFactory(new NpgsqlConnectionFactory());
        }
    }
}
