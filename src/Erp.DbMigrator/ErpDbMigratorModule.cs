using Erp.Infrastructure;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace Erp.DbMigrator;

[DependsOn(typeof(AbpAutofacModule), typeof(ErpInfrastructureModule))]
public sealed class ErpDbMigratorModule : AbpModule
{
}
