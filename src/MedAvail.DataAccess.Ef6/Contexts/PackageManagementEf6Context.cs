using Microsoft.EntityFrameworkCore;
using MedAvail.DataAccess.Ef6.Entities;

namespace MedAvail.DataAccess.Ef6.Contexts
{
    /// <summary>
    /// EF Core context bound to MedAvailPackageManagementDb. The provider is
    /// Npgsql (EF Core). The context is constructed with DbContextOptions so the
    /// connection string is supplied by the shared connection-string provider.
    /// </summary>
    public class PackageManagementEf6Context : DbContext
    {
        public PackageManagementEf6Context(DbContextOptions<PackageManagementEf6Context> options)
            : base(options) { }

        public DbSet<PackageDefinitionEf6> PackageDefinitions { get; set; } = null!;
        public DbSet<PackageIdMapEf6> PackageIdMaps { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PackageIdMapEf6>().HasNoKey().ToTable("package_id_map");

            modelBuilder.Entity<PackageDefinitionEf6>(e =>
            {
                e.Property(p => p.PackageSize).HasColumnType("decimal(12,3)");
                // Replace [Timestamp] AuditId with xmin (PostgreSQL system column)
                e.Property(p => p.AuditId).HasColumnName("xmin").IsRowVersion();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
