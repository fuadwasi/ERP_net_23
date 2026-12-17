using System.Text.Json;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class ModuleRegistry : IModuleRegistry
{
    private readonly IModuleRepository _modules;
    private readonly IEntitlementRepository _entitlements;
    private readonly ICacheInvalidationService _invalidation;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICacheService _cache;

    public ModuleRegistry(IModuleRepository modules, IEntitlementRepository entitlements, ICacheInvalidationService invalidation, IAuditService audit, IUnitOfWork uow, IClock clock, ICacheService cache)
    { _modules = modules; _entitlements = entitlements; _invalidation = invalidation; _audit = audit; _uow = uow; _clock = clock; _cache = cache; }

    public async Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default) => await _cache.GetOrCreateAsync("platform", "Modules", "all", token => _modules.ListAsync(token), new CachePolicy(600), ct);
    public async Task<PagedResult<ModuleRegistration>> ListPagedAsync(int page, int pageSize, CancellationToken ct = default) => await _modules.ListPagedAsync(page, pageSize, ct);

    public async Task<ModuleRegistration> RegisterAsync(ModuleManifest manifest, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(manifest.ModuleId) || string.IsNullOrWhiteSpace(manifest.DisplayName)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Module ID and display name are required.");
        if (!manifest.LocalizationLocales.Contains("bn-BD") || !manifest.LocalizationLocales.Contains("en"))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Module manifest must declare bn-BD and en localization metadata.");
        if (string.IsNullOrWhiteSpace(manifest.CoreCompatibilityRange)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Core compatibility range is required.");
        if (await _modules.GetByModuleIdAsync(manifest.ModuleId, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Module ID already registered.");
        var registration = new ModuleRegistration
        {
            ModuleId = manifest.ModuleId.Trim(),
            DisplayName = manifest.DisplayName.Trim(),
            Version = string.IsNullOrWhiteSpace(manifest.Version) ? "1.0.0" : manifest.Version,
            CoreCompatibilityRange = manifest.CoreCompatibilityRange,
            ManifestJson = JsonSerializer.Serialize(manifest),
            IsEnabledByDefault = true,
            RegisteredAtUtc = _clock.UtcNow
        };
        await _modules.AddAsync(registration, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "module.register", "ModuleRegistration", registration.Id.ToString(), details: new { registration.ModuleId, registration.Version }, ct: ct);
        await _invalidation.InvalidatePlatformAsync("Modules", ct);
        return registration;
    }

    public async Task<bool> IsModuleEnabledAsync(Guid tenantId, string moduleId, CancellationToken ct = default)
    {
        var registrations = await ListAsync(ct);
        var global = registrations.FirstOrDefault(m => string.Equals(m.ModuleId, moduleId, StringComparison.OrdinalIgnoreCase));
        if (global is null) throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
        if (!global.IsEnabledByDefault) return false;
        var enabled = await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Modules", $"enabled:{moduleId}", async token =>
        {
            var reg = await _modules.GetByModuleIdAsync(moduleId, token) ?? throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
            var entitlement = await _entitlements.GetAsync(tenantId, "module:" + moduleId, token);
            if (entitlement is not null && (!entitlement.IsEnabled || (entitlement.ExpiresAtUtc.HasValue && entitlement.ExpiresAtUtc <= _clock.UtcNow))) return false;
            var tenantModule = await _modules.GetTenantModuleAsync(tenantId, moduleId, token);
            return tenantModule?.IsEnabled ?? reg.IsEnabledByDefault;
        }, new CachePolicy(600), ct);
        return enabled;
    }

    public async Task<ModuleRegistration> SetGlobalModuleEnabledAsync(string moduleId, bool enabled, CancellationToken ct = default)
    {
        var registration = await _modules.GetByModuleIdAsync(moduleId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
        registration.IsEnabledByDefault = enabled;
        await _modules.UpdateAsync(registration, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidatePlatformAsync("Modules", ct);
        await _audit.AppendAsync(null, "module.global.set", "ModuleRegistration", registration.Id.ToString(), details: new { registration.ModuleId, enabled }, ct: ct);
        return registration;
    }

    public async Task SetTenantModuleAsync(Guid tenantId, string moduleId, bool enabled, CancellationToken ct = default)
    {
        var reg = await _modules.GetByModuleIdAsync(moduleId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
        var tenantModule = await _modules.GetTenantModuleAsync(tenantId, moduleId, ct);
        if (tenantModule is null)
        {
            await _modules.AddTenantModuleAsync(new TenantModuleEnablement { TenantId = tenantId, ModuleId = reg.ModuleId, IsEnabled = enabled, EnabledAtUtc = _clock.UtcNow }, ct);
        }
        else
        {
            tenantModule.IsEnabled = enabled; tenantModule.EnabledAtUtc = _clock.UtcNow;
            await _modules.UpdateTenantModuleAsync(tenantModule, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Modules", ct);
        await _audit.AppendAsync(tenantId, "module.set", "TenantModuleEnablement", moduleId, details: new { moduleId, enabled }, ct: ct);
    }
}
