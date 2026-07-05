using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;
using MedAvail.Common.Models;
using MedAvail.Common.Repositories;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF Core implementation of IPackageIdMapRepository against
    /// MedAvailPackageManagementDb. Reads use LINQ; writes use parameterized
    /// ExecuteSqlInterpolated (the table is effectively keyless).
    /// </summary>
    public sealed class Ef6PackageIdMapRepository : IPackageIdMapRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6PackageIdMapRepository(Ef6ContextFactory factory) => _factory = factory;

        public MedAvailDatabase Database => MedAvailDatabase.PackageManagement;

        public IReadOnlyList<PackageIdMapDto> GetAll()
        {
            using var ctx = _factory.CreatePackageManagement();
            return ctx.PackageIdMaps.AsNoTracking()
                .OrderBy(x => x.PackageId)
                .ToList()
                .Select(e => new PackageIdMapDto { PackageId = e.PackageId, PackageGuid = e.PackageGuid })
                .ToList();
        }

        public PackageIdMapDto? GetByPackageId(int packageId)
        {
            using var ctx = _factory.CreatePackageManagement();
            var e = ctx.PackageIdMaps.AsNoTracking().FirstOrDefault(x => x.PackageId == packageId);
            return e is null ? null : new PackageIdMapDto { PackageId = e.PackageId, PackageGuid = e.PackageGuid };
        }

        public int CountByPackageId(int packageId)
        {
            using var ctx = _factory.CreatePackageManagement();
            return ctx.PackageIdMaps.Count(x => x.PackageId == packageId);
        }

        public int Insert(PackageIdMapDto row)
        {
            using var ctx = _factory.CreatePackageManagement();
            return ctx.Database.ExecuteSqlInterpolated(
                $"INSERT INTO package_id_map (package_id, package_guid) VALUES ({row.PackageId}, {row.PackageGuid})");
        }

        public int UpdateGuid(int packageId, string? newGuid)
        {
            using var ctx = _factory.CreatePackageManagement();
            return ctx.Database.ExecuteSqlInterpolated(
                $"UPDATE package_id_map SET package_guid = {newGuid} WHERE package_id = {packageId}");
        }

        public int Delete(int packageId)
        {
            using var ctx = _factory.CreatePackageManagement();
            return ctx.Database.ExecuteSqlInterpolated(
                $"DELETE FROM package_id_map WHERE package_id = {packageId}");
        }
    }
}
