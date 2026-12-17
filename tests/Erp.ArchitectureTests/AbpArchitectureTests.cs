using System.Xml.Linq;
using Erp.Application;
using Erp.Domain;
using Erp.Domain.Entities;
using Erp.Infrastructure;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Erp.ArchitectureTests;

public class AbpArchitectureTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erp.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found");
    }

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

    [Fact]
    public void Abp_WhenModuleBoundariesInspected_AllLogicalCapabilitiesAreSeparateProjects()
    {
        var expected = new[]
        {
            "Core", "Tenancy", "Identity", "Organization", "Authorization", "Configuration", "Communication",
            "Workflow", "Audit", "Documents", "Localization", "Legal", "Operations", "Integrations", "Platform"
        };
        var referencedAssemblies = typeof(ErpInfrastructureModule).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var name in expected)
        {
            var projectPath = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}", $"Erp.{name}.csproj");
            Assert.True(File.Exists(projectPath), $"Missing module project Erp.{name}");
            var doc = XDocument.Load(projectPath);
            var refs = doc.Descendants("ProjectReference").Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
            Assert.DoesNotContain(refs, r => r.Contains("Infrastructure") || r.Contains("Erp.Api") || r.Contains("Modules"));
            Assert.Contains(referencedAssemblies, a => a == $"Erp.{name}");
        }

        var migratedEntities = new Dictionary<string, string>
        {
            ["Tenancy"] = "TenancyEntities.cs",
            ["Identity"] = "IdentityEntities.cs",
            ["Organization"] = "OrganizationEntities.cs",
            ["Communication"] = "CommunicationEntities.cs",
            ["Configuration"] = "ConfigurationEntities.cs",
            ["Operations"] = "OperationsEntities.cs"
        };
        foreach (var (name, file) in migratedEntities)
        {
            var moduleFile = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}", "Entities", file);
            var legacyFile = Path.Combine(RepoRoot(), "src", "Erp.Domain", "Entities", file);
            Assert.True(File.Exists(moduleFile), $"Expected {file} to live in Erp.{name}");
            Assert.False(File.Exists(legacyFile), $"{file} should no longer live in Erp.Domain");
            var projectPath = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}", $"Erp.{name}.csproj");
            var refs = XDocument.Load(projectPath).Descendants("ProjectReference")
                .Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
            Assert.DoesNotContain(refs, r => r.Contains("Erp.Application"));
        }
    }
}
