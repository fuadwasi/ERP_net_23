using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Integrations;

/// <summary>
/// ABP module boundary for the Integrations capability: API clients, webhooks, entitlements, search and notifications.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpIntegrationsModule : AbpModule
{
    public const string ModuleName = "Integrations";
}