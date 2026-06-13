using System.Data.Entity;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 DbConfiguration for PostgreSQL via EntityFramework6.Npgsql.
    /// Registered via [DbConfigurationType] on each context.
    /// </summary>
    public sealed class Ef6NpgsqlConfiguration : DbConfiguration
    {
        public Ef6NpgsqlConfiguration()
        {
            SetProviderServices("Npgsql", NpgsqlServices.Instance);
            SetProviderFactory("Npgsql", NpgsqlFactory.Instance);
            SetDefaultConnectionFactory(new NpgsqlConnectionFactory());
        }
    }
}
