using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Configuration.Infrastructure.Persistence;

public sealed class ConfigurationRepository : RepositoryBase<ConfigurationValue>, IConfigurationRepository
{
    public ConfigurationRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ConfigurationDefinition>> ListDefinitionsAsync(CancellationToken ct = default) => await Db.ConfigurationDefinitions.OrderBy(x => x.Key).ToListAsync(ct);
    public async Task<ConfigurationDefinition?> GetDefinitionAsync(string key, CancellationToken ct = default) => await Db.ConfigurationDefinitions.FirstOrDefaultAsync(x => x.Key == key, ct);
    public async Task AddDefinitionAsync(ConfigurationDefinition definition, CancellationToken ct = default) => await Db.ConfigurationDefinitions.AddAsync(definition, ct);
    public async Task<IReadOnlyList<ConfigurationValue>> ListValuesAsync(Guid? tenantId, string key, DateTime asOfUtc, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(v => v.Key == key && (v.TenantId == null || v.TenantId == tenantId) && v.EffectiveFromUtc <= asOfUtc && (v.EffectiveToUtc == null || v.EffectiveToUtc > asOfUtc)).ToListAsync(ct);
    public async Task<IReadOnlyList<ConfigurationValue>> ListAllTenantValuesAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(v => v.TenantId == tenantId).ToListAsync(ct);
    public async Task AddVersionAsync(ConfigurationVersion version, CancellationToken ct = default) => await Db.ConfigurationVersions.AddAsync(version, ct);
    public async Task<IReadOnlyList<ConfigurationVersion>> ListVersionsAsync(Guid? tenantId, string key, CancellationToken ct = default)
        => await Db.ConfigurationVersions.IgnoreQueryFilters().Where(v => v.Key == key && (v.TenantId == tenantId || v.TenantId == null)).OrderBy(v => v.Version).ToListAsync(ct);
    public async Task AddValueAsync(ConfigurationValue value, CancellationToken ct = default) => await Set.AddAsync(value, ct);
    public Task UpdateValueAsync(ConfigurationValue value, CancellationToken ct = default) { Set.Update(value); return Task.CompletedTask; }
}
public sealed class SecretReferenceRepository : RepositoryBase<SecretReference>, ISecretReferenceRepository
{
    public SecretReferenceRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<SecretReference>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public override async Task<SecretReference?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == id, ct);
}
