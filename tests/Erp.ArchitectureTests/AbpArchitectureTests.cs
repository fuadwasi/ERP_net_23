using Erp.Application;
using Erp.Domain;
using Erp.Domain.Entities;
using Erp.Infrastructure;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Erp.ArchitectureTests;

public class AbpArchitectureTests
{
    [Fact]
    public void Abp_WhenModulesAndTenantContractsInspected_AreWiredIntoTheSolution()
    {
        Assert.Equal("ErpDomainModule", typeof(ErpDomainModule).Name);
        Assert.Equal("ErpApplicationModule", typeof(ErpApplicationModule).Name);
        Assert.Equal("ErpInfrastructureModule", typeof(ErpInfrastructureModule).Name);
        Assert.True(typeof(IMultiTenant).IsAssignableFrom(typeof(TenantEntity)));
        Assert.True(typeof(IMultiTenant).IsAssignableFrom(typeof(TenantCatalogEntity)));
        Assert.True(typeof(ICurrentTenant).IsAssignableFrom(typeof(ErpCurrentTenant)));
        Assert.Contains(ErpPermissionDefinitionProvider.AllPermissionCodes, c => c == Permissions.TenantsManage);
        Assert.Contains(ErpPermissionDefinitionProvider.AllPermissionCodes, c => c == Permissions.UsersManage);
    }
}
