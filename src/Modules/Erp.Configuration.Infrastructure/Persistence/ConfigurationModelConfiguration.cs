using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Configuration.Infrastructure.Persistence;

public sealed class ConfigurationModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<ConfigurationDefinition>().HasIndex(x => x.Key).IsUnique();
    }
}
