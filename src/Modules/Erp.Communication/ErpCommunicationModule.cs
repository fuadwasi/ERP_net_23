using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Communication;

/// <summary>
/// ABP module boundary for the Communication capability: Queue-only email, provider configuration, templates, dispatcher, suppressions and notifications.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpCommunicationModule : AbpModule
{
    public const string ModuleName = "Communication";
}