using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Crm;

/// <summary>
/// ABP module boundary for the CRM Quotations &amp; Deal Management capability.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpCrmModule : AbpModule
{
    public const string ModuleName = "Crm";
    public const string ModuleId = "crm.quotations";
    public const string EntitlementKey = "module:crm.quotations";
}
