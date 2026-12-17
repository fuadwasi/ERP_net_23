using Erp.Infrastructure;
using Erp.Modules.Core.Infrastructure;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace Erp.DbMigrator;

[DependsOn(typeof(AbpAutofacModule), typeof(ErpInfrastructureModule), typeof(ErpCoreInfrastructureModule))]
public sealed class ErpDbMigratorModule : AbpModule
{
}
