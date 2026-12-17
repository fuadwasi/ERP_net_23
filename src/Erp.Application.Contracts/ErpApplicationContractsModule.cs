using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Application;

/// <summary>
/// Shared application contracts (interfaces, repository contracts, error codes,
/// policies and tenant context abstractions) consumed by the capability
/// application modules without depending on the legacy application layer.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule))]
public sealed class ErpApplicationContractsModule : AbpModule
{
}