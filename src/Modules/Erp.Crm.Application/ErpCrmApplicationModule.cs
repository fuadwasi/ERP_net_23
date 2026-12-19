using Erp.Application;
using Erp.Modules.Crm;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Crm.Application;

[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpCrmModule))]
public sealed class ErpCrmApplicationModule : AbpModule
{
    public const string ModuleName = "Crm.Application";
}
