using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Legal;

/// <summary>
/// ABP module boundary for the Legal capability: Bangladesh legal rule sets, versions, sign-offs, calendars and statutory templates.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpLegalModule : AbpModule
{
    public const string ModuleName = "Legal";
}