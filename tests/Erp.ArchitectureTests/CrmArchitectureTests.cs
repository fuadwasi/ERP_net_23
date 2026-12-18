using System.Xml.Linq;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Modules.Crm;
using Xunit;

namespace Erp.ArchitectureTests;

public class CrmArchitectureTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erp.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found");
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { RepoRoot() }.Concat(parts).ToArray()));

    private static IEnumerable<string> SourceFiles(string relativeDir) => Directory.EnumerateFiles(Path.Combine(RepoRoot(), relativeDir), "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains("Migrations"));

    [Fact]
    public void Crm_WhenProjectsInspected_FollowModuleBoundariesAndRepositoryPerAggregate()
    {
        foreach (var project in new[] { "Crm", "Crm.Application", "Crm.Infrastructure" })
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{project}", $"Erp.{project}.csproj")), $"Missing Erp.{project}");
        Assert.Equal("ErpCrmModule", typeof(ErpCrmModule).Name);
        Assert.Equal("crm.quotations", ErpCrmModule.ModuleId);

        var appCsproj = XDocument.Load(Path.Combine(RepoRoot(), "src", "Modules", "Erp.Crm.Application", "Erp.Crm.Application.csproj"));
        var appRefs = appCsproj.Descendants("ProjectReference").Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
        Assert.DoesNotContain(appRefs, r => r.Contains("Infrastructure") || r.Contains("Erp.Api"));
        var appPackages = appCsproj.Descendants("PackageReference").Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
        Assert.DoesNotContain(appPackages, p => p.Contains("EntityFrameworkCore") || p.Contains("AspNetCore"));

        var contracts = Read("src", "Modules", "Erp.Crm.Application", "CrmContracts.cs");
        foreach (var repo in new[] { "ICrmCustomerRepository", "ICrmProductRepository", "ICrmPriceListRepository", "ICrmSalespersonRepository", "ICrmDealRepository", "ICrmQuotationRepository", "ICrmIdempotencyRepository", "ICrmNoticeLogRepository" })
            Assert.Contains($"interface {repo}", contracts);
        Assert.DoesNotContain("IQueryable", contracts);

        foreach (var file in SourceFiles("src/Modules/Erp.Crm.Application"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("using Microsoft.EntityFrameworkCore", text);
            Assert.DoesNotContain("DbContext", text);
            Assert.DoesNotContain("IMemoryCache", text);
            Assert.DoesNotContain("MemoryCacheEntryOptions", text);
        }
        foreach (var file in SourceFiles("src/Modules/Erp.Crm.Infrastructure").Concat(SourceFiles("src/Modules/Erp.Crm")).Concat(SourceFiles("src/Modules/Erp.Crm.Application")).Append(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsCrm.cs")))
        {
            var text = File.ReadAllText(file);
            foreach (var forbidden in new[] { "SmtpClient", "MailKit", "System.Net.Mail", "FluentEmail", "IMemoryCache", "MemoryCacheEntryOptions" })
                Assert.DoesNotContain(forbidden, text);
        }
    }

    [Fact]
    public void Crm_WhenPersistenceInspected_AllEntitiesHaveTenantFilterAndRlsMigrationParity()
    {
        var entityNames = new[]
        {
            "CrmCustomer", "CrmProduct", "CrmPriceList", "CrmPriceListItem", "CrmSalesperson", "CrmDeal", "CrmQuotation",
            "CrmQuotationLine", "CrmQuotationApproval", "CrmQuotationEvidence", "CrmQuotationPdf", "CrmIdempotencyKey", "CrmNoticeLog", "CrmSetting"
        };
        foreach (var name in entityNames)
        {
            var type = typeof(CrmCustomer).Assembly.GetTypes().FirstOrDefault(t => t.Name == name);
            Assert.NotNull(type);
            Assert.True(typeof(TenantEntity).IsAssignableFrom(type), $"{name} must derive TenantEntity and receive EF query filter");
        }
        var modelConfig = Read("src", "Modules", "Erp.Crm.Infrastructure", "Persistence", "CrmModelConfiguration.cs");
        foreach (var name in entityNames) Assert.Contains($"Entity<{name}>", modelConfig);
        Assert.Contains("HasQueryFilter", Read("src", "Erp.Infrastructure", "Persistence", "ErpDbContext.cs"));

        var migrationFile = Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "Persistence", "Migrations"), "*CrmQuotationsModule.cs")
            .Single(f => !f.EndsWith("Designer.cs", StringComparison.Ordinal));
        var migration = File.ReadAllText(migrationFile);
        var tables = new[] { "CrmCustomers", "CrmProducts", "CrmPriceLists", "CrmPriceListItems", "CrmSalespeople", "CrmDeals", "CrmQuotations", "CrmQuotationLines", "CrmQuotationApprovals", "CrmQuotationEvidence", "CrmQuotationPdfs", "CrmIdempotencyKeys", "CrmNoticeLogs", "CrmSettings" };
        Assert.Contains("ALTER SECURITY POLICY dbo.TenantStrictPolicy", migration);
        foreach (var table in tables)
        {
            Assert.Contains($"name: \"{table}\"", migration);
            Assert.Contains($"ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.{table}", migration);
            Assert.Contains($"ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.{table}", migration);
        }
        Assert.Contains("FK_CrmDeals_CrmQuotations_WonQuotationId", migration);
        Assert.Contains("name: \"IX_AuditEvents_TenantId_ResourceType_ResourceId_OccurredAtUtc\"", migration);
        foreach (var constraint in new[] { "CK_CrmDeals_Stage", "CK_CrmDeals_ExpectedAmount", "CK_CrmDeals_WonPair", "CK_CrmDeals_LostFields", "CK_CrmDeals_LostOther", "CK_CrmQuotations_Status", "CK_CrmQuotations_ApprovalStatus", "CK_CrmQuotationLines_Quantity", "CK_CrmPriceLists_Currency" })
            Assert.Contains(constraint, modelConfig);
    }

    [Fact]
    public void Crm_WhenCatalogInspected_PermissionsFeaturesRolesTemplatesAndLocalizationAreRegistered()
    {
        foreach (var code in new[] { CrmPermissions.CustomersRead, CrmPermissions.DealsReassign, CrmPermissions.QuotationsApprove, CrmPermissions.DashboardDirector, CrmPermissions.SettingsManage, CrmPermissions.DemoDataManage })
            Assert.Contains(code, ErpPermissionDefinitionProvider.AllPermissionCodes);
        Assert.Contains(ErpFeatures.Definitions(), d => d.Key == ErpFeatures.CrmQuotations && d.DefaultValue == "false");
        Assert.Contains("module:crm.quotations", Read("src", "Erp.Api", "ApiSupport.cs"));
        Assert.Equal("CrmSalesperson", CrmConstants.RoleCodes.Salesperson);
        Assert.Equal("CrmSalesDirector", CrmConstants.RoleCodes.SalesDirector);
        Assert.Equal("CrmAdmin", CrmConstants.RoleCodes.Admin);
        Assert.Equal("crm.quotations", CrmConstants.ModuleId);
        Assert.Equal("module:crm.quotations", CrmConstants.Entitlement);
        var seeder = Read("src", "Erp.Infrastructure", "Persistence", "DbSeeder.Crm.cs");
        foreach (var token in new[] { "CrmConstants.RoleCodes.Salesperson", "CrmConstants.RoleCodes.SalesDirector", "CrmConstants.RoleCodes.Admin", "CrmConstants.ModuleId", "CrmConstants.Entitlement", "bn-BD", "CrmApprovalRequested", "CrmApprovalDecided", "CrmDealWon", "CrmExpirySoon" })
            Assert.Contains(token, seeder);
        Assert.Contains("CrmMetadata", Read("src", "Erp.Application.Contracts", "Policies.cs"));
    }

    [Fact]
    public void Crm_WhenAngularUiInspected_UsesRestProxyAndGuards()
    {
        var webRoot = Path.Combine(RepoRoot(), "web", "src", "app");
        Assert.True(File.Exists(Path.Combine(webRoot, "proxy", "api", "crm.service.ts")));
        var proxy = File.ReadAllText(Path.Combine(webRoot, "proxy", "api", "crm.service.ts"));
        Assert.Contains("inject(RestService)", proxy);
        Assert.Contains("PagedApiService", proxy);
        Assert.Contains("/api/app/crm/", proxy);
        Assert.Contains("getDeal = (id: string)", proxy);
        var guard = File.ReadAllText(Path.Combine(webRoot, "crm.guard.ts"));
        Assert.Contains("getModulesByModuleIdEnabled('crm.quotations')", guard);
        Assert.Contains("getMyWorkspace", guard);
        Assert.Contains("crmPermission", guard);
        var routes = File.ReadAllText(Path.Combine(webRoot, "app.routes.ts"));
        foreach (var route in new[] { "crm/deals", "crm/deals/:id", "crm/approvals", "crm/dashboard", "crm/reference" })
        {
            Assert.Contains($"path: '{route}'", routes);
            Assert.Contains("crmGuard", routes);
        }
        var layout = File.ReadAllText(Path.Combine(webRoot, "admin-layout.component.ts"));
        foreach (var perm in new[] { "crm.deals.read", "crm.quotations.approve", "crm.dashboard.director", "crm.settings.manage" })
            Assert.Contains(perm, layout);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(webRoot, "crm"), "*.component.ts"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("this.api.get(", text);
            Assert.DoesNotContain("this.api.post(", text);
            Assert.DoesNotContain("this.api.put(", text);
            Assert.DoesNotContain("this.api.delete(", text);
            Assert.Contains("../proxy/api/crm.service", text);
            Assert.Contains("i18n.t(", text);
        }
    }
}
