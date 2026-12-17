using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Tenancy.Infrastructure.Persistence;

public sealed class TenancyModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<Tenant>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Plan>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<TenantDomain>().HasIndex(x => x.Domain).IsUnique();
        modelBuilder.Entity<SupportAccessGrant>().HasIndex(x => new { x.TenantId, x.SupportEngineerUserId, x.Status });
    }
}
