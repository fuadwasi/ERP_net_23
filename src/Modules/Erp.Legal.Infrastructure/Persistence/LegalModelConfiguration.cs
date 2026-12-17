using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Legal.Infrastructure.Persistence;

public sealed class LegalModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<BangladeshLegalRuleSet>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<BangladeshLegalRuleVersion>().HasIndex(x => new { x.TenantId, x.RuleSetId, x.Version }).IsUnique();
    }
}
