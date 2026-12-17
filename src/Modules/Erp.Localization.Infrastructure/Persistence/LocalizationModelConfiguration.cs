using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Localization.Infrastructure.Persistence;

public sealed class LocalizationModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<LocalizationResource>().HasIndex(x => new { x.TenantId, x.Module, x.ResourceKey, x.Locale, x.Version }).IsUnique();
    }
}
