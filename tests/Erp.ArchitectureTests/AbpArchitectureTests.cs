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

    [Fact]
    public void Abp_WhenOpenIddictStoresInspected_UseExistingSessionsAndRetireLegacyAuthRoutes()
    {
        var core = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsCore.cs"));
        Assert.DoesNotContain("/api/v1/auth", core);

        var openIddict = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsOpenIddict.cs"));
        var pipeline = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "OpenIddictServerPipeline.cs"));
        Assert.Contains("/connect/token", pipeline);
        Assert.Contains("/.well-known/openid-configuration", pipeline);
        Assert.Contains("/connect/revocation", pipeline);
        Assert.Contains("/connect/revocation", openIddict);
        Assert.Contains("/connect/session/tenant", openIddict);
        Assert.Contains("/connect/memberships", openIddict);
        Assert.Contains("/connect/logout", openIddict);
        Assert.Contains("/connect/mfa/enroll", openIddict);
        Assert.Contains("/connect/recovery/request", openIddict);
        Assert.Contains("/connect/sessions", openIddict);

        var storeFile = Path.Combine(RepoRoot(), "src", "Modules", "Erp.Identity.Infrastructure", "OpenIddictStoreAdapters.cs");
        Assert.True(File.Exists(storeFile));
        var stores = File.ReadAllText(storeFile);
        Assert.Contains("IOpenIddictTokenStore<ErpOpenIddictToken>", stores);
        Assert.Contains("IOpenIddictApplicationStore<ErpOpenIddictApplication>", stores);
        Assert.Contains("UserSession", stores);

        var proxy = File.ReadAllText(Path.Combine(RepoRoot(), "web", "src", "app", "proxy", "api", "auth.service.ts"));
        Assert.DoesNotContain("/api/v1/auth", proxy);
        Assert.Contains("/connect/token", proxy);
        var apiService = File.ReadAllText(Path.Combine(RepoRoot(), "web", "src", "app", "api.service.ts"));
        Assert.DoesNotContain("/api/v1/auth", apiService);
        Assert.Contains("/connect/token", apiService);
    }

    [Fact]
    public void Abp_WhenIdentityStoreBridgeInspected_UsesExistingIdentityTablesForCredentials()
    {
        var authService = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Modules", "Erp.Identity.Application", "AuthService.cs"));
        Assert.Contains("_identityCredentials.VerifyPasswordAsync(user, password, ct)", authService);
        Assert.DoesNotContain("_hasher.Verify(user.PasswordHash, password)", authService);

        var identityInfraDir = Path.Combine(RepoRoot(), "src", "Modules", "Erp.Identity.Infrastructure");
        Assert.True(File.Exists(Path.Combine(identityInfraDir, "ErpIdentityRepositories.cs")));
        var repositories = File.ReadAllText(Path.Combine(identityInfraDir, "ErpIdentityRepositories.cs"));
        Assert.Contains("IIdentityUserRepository", repositories);
        Assert.Contains("IIdentityRoleRepository", repositories);
        Assert.Contains("ErpIdentityPasswordHasher", repositories);
        Assert.Contains("AbpIdentityCredentialVerifier", repositories);
        var module = File.ReadAllText(Path.Combine(identityInfraDir, "ErpIdentityInfrastructureModule.cs"));
        Assert.Contains("IIdentityUserRepository", module);
        Assert.Contains("IIdentityRoleRepository", module);
        Assert.Contains("IIdentityCredentialVerifier", module);
    }

    [Fact]
    public void Abp_WhenApplicationContractsAndModulesInspected_CapabilityServicesLiveInModuleProjects()
    {
        var contractsProject = Path.Combine(RepoRoot(), "src", "Erp.Application.Contracts", "Erp.Application.Contracts.csproj");
        Assert.True(File.Exists(contractsProject));
        foreach (var contractFile in new[] { "Abstractions.cs", "Repositories.cs", "Errors.cs", "Policies.cs", "TenantContext.cs" })
        {
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "src", "Erp.Application.Contracts", contractFile)));
            Assert.False(File.Exists(Path.Combine(RepoRoot(), "src", "Erp.Application", contractFile)));
        }

        var migratedServices = new Dictionary<string, string[]>
        {
            ["Tenancy"] = ["TenantService.cs"],
            ["Identity"] = ["AuthService.cs", "AccountService.cs"],
            ["Organization"] = ["OrganizationService.cs"],
            ["Communication"] = ["CommunicationService.cs"],
            ["Configuration"] = ["ConfigurationAndSecretsService.cs", "ErpSettings.cs"],
            ["Authorization"] = ["AuthorizationService.cs"],
            ["Audit"] = ["AuditService.cs", "DataGovernanceService.cs"],
            ["Workflow"] = ["WorkflowService.cs"],
            ["Localization"] = ["LocalizationService.cs"],
            ["Legal"] = ["LegalService.cs"],
            ["Platform"] = ["SupportAccessService.cs"],
            ["Operations"] = ["OperationsService.cs", "BulkImportService.cs", "ModuleRegistry.cs"]
        };
        foreach (var (name, files) in migratedServices)
        {
            var projectPath = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}.Application", $"Erp.{name}.Application.csproj");
            Assert.True(File.Exists(projectPath), $"Missing module application project Erp.{name}.Application");
            var refs = XDocument.Load(projectPath).Descendants("ProjectReference")
                .Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
            Assert.Contains(refs, r => r.Contains("Erp.Application.Contracts"));
            Assert.DoesNotContain(refs, r => r.EndsWith("Erp.Application.csproj", StringComparison.OrdinalIgnoreCase));
            foreach (var file in files)
            {
                Assert.True(File.Exists(Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}.Application", file)));
                Assert.False(File.Exists(Path.Combine(RepoRoot(), "src", "Erp.Application", file)));
            }
        }
    }

    [Fact]
    public void Abp_WhenInfrastructureServicesInspected_LiveInCapabilityInfrastructureModules()
    {
        var migratedInfrastructure = new Dictionary<string, string[]>
        {
            ["Core.Infrastructure"] = ["SecurityAndCacheServices.cs"],
            ["Communication.Infrastructure"] = ["EmailInfrastructure.cs", "ErpEmailDispatchWorker.cs"],
            ["Documents.Infrastructure"] = ["LocalDocumentStorage.cs"],
            ["Operations.Infrastructure"] = ["ImportExportAndQueueServices.cs"],
            ["Localization.Infrastructure"] = ["QuestPdfRenderer.cs"],
            ["Audit.Infrastructure"] = ["ErpAbpAuditStore.cs"],
            ["Identity.Infrastructure"] = ["ErpIdentityStoreAdapter.cs"]
        };
        foreach (var (name, files) in migratedInfrastructure)
        {
            var projectPath = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}", $"Erp.{name}.csproj");
            Assert.True(File.Exists(projectPath), $"Missing infrastructure module project Erp.{name}");
            foreach (var file in files)
            {
                Assert.True(File.Exists(Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{name}", file)));
                Assert.False(File.Exists(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "Services", file)));
            }
        }
        var registration = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "ServiceCollectionExtensions.cs"));
        Assert.DoesNotContain("AddSingleton<EmailDispatcher>", registration);
        Assert.DoesNotContain("AddSingleton<ICacheService, MemoryCacheService>", registration);
        Assert.DoesNotContain("AddSingleton<IDocumentStorage, LocalDocumentStorage>", registration);
        Assert.DoesNotContain("AddSingleton<IPdfRenderer, QuestPdfRenderer>", registration);
    }

    [Fact]
    public void Abp_WhenOrganizationRoutesInspected_UseAppRouteAndRetireV1Compatibility()
    {
        var endpoints = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsOrgAuthConfig.cs"));
        Assert.DoesNotContain("/api/v1/org", endpoints);
        Assert.Contains("/api/app/org", endpoints);
        var support = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "ApiSupport.cs"));
        Assert.Contains("(\"/api/app/org\", \"module:core.organization\")", support);
        var proxy = File.ReadAllText(Path.Combine(RepoRoot(), "web", "src", "app", "proxy", "api", "organization.service.ts"));
        Assert.DoesNotContain("/api/v1/org", proxy);
        Assert.Contains("/api/app/org", proxy);
    }

    [Fact]
    public void Abp_WhenMigratedCapabilitiesInspected_UseAppRoutesAndRetireV1Compatibility()
    {
        var endpointsOps = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsOps.cs"));
        var endpointsCore = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsOrgAuthConfig.cs"));
        var endpointsApiCore = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsCore.cs"));
        Assert.Contains("/api/app/workflow", endpointsOps);
        Assert.Contains("/api/app/numbering", endpointsOps);
        Assert.Contains("/api/app/jobs", endpointsOps);
        Assert.Contains("/api/app/audit", endpointsOps);
        Assert.Contains("/api/app/modules", endpointsOps);
        Assert.Contains("/api/app/documents", endpointsOps);
        Assert.Contains("/api/app/localization", endpointsOps);
        Assert.Contains("/api/app/legal", endpointsOps);
        Assert.Contains("/retention-policies", endpointsOps);
        Assert.Contains("MapGroup(\"/api/app\")", endpointsOps);
        Assert.DoesNotContain("/api/v1", endpointsOps);
        Assert.Contains("/api/app/config", endpointsCore);
        Assert.Contains("/api/app/secrets", endpointsCore);
        Assert.Contains("MapGroup(\"/api/app\")", endpointsCore);
        Assert.DoesNotContain("/api/v1", endpointsCore);
        Assert.Contains("MapGroup(\"/api/app\")", endpointsApiCore);
        Assert.DoesNotContain("/api/v1", endpointsApiCore);
        foreach (var retired in new[]
        {
            "/api/v1/config", "/api/v1/secrets", "/api/v1/workflow", "/api/v1/numbering", "/api/v1/jobs",
            "/api/v1/roles", "/api/v1/permissions", "/api/v1/approval-limits", "/api/v1/delegations",
            "/api/v1/data-access-policies", "/api/v1/audit", "/api/v1/modules", "/api/v1/retention",
            "/api/v1/documents", "/api/v1/imports", "/api/v1/exports", "/api/v1/api-clients",
            "/api/v1/webhook-subscriptions", "/api/v1/entitlements", "/api/v1/search", "/api/v1/notifications",
            "/api/v1/email", "/api/v1/email-queue", "/api/v1/communications", "/api/v1/localization", "/api/v1/legal",
            "/api/v1/tenants", "/api/v1/platform/tenants", "/api/v1/platform/audit", "/api/v1/users",
            "/api/v1/invitations", "/api/v1/support-access", "/api/v1/platform/support-access"
        })
        {
            Assert.DoesNotContain(retired, endpointsOps);
            Assert.DoesNotContain(retired, endpointsCore);
            Assert.DoesNotContain(retired, endpointsApiCore);
        }
        var proxyDir = Path.Combine(RepoRoot(), "web", "src", "app", "proxy", "api");
        foreach (var (file, route) in new[]
        {
            ("configuration.service.ts", "/api/app/config"),
            ("secrets.service.ts", "/api/app/secrets"),
            ("workflow.service.ts", "/api/app/workflow"),
            ("numbering.service.ts", "/api/app/numbering"),
            ("jobs.service.ts", "/api/app/jobs"),
            ("authorization.service.ts", "/api/app/roles"),
            ("audit.service.ts", "/api/app/audit"),
            ("modules.service.ts", "/api/app/modules"),
            ("governance.service.ts", "/api/app/retention"),
            ("documents.service.ts", "/api/app/documents"),
            ("bulk.service.ts", "/api/app/imports"),
            ("integrations.service.ts", "/api/app/api-clients"),
            ("communication.service.ts", "/api/app/email-queue"),
            ("localization.service.ts", "/api/app/localization"),
            ("legal.service.ts", "/api/app/legal"),
            ("tenants.service.ts", "/api/app/tenants"),
            ("users.service.ts", "/api/app/users"),
            ("support-access.service.ts", "/api/app/support-access")
        })
        {
            var text = File.ReadAllText(Path.Combine(proxyDir, file));
            Assert.Contains(route, text);
            Assert.DoesNotContain(route.Replace("/api/app/", "/api/v1/", StringComparison.Ordinal), text);
        }
        var i18n = File.ReadAllText(Path.Combine(RepoRoot(), "web", "src", "app", "i18n.service.ts"));
        Assert.Contains("/api/app/localization/resources", i18n);
        Assert.Contains("/api/app/users/me/preferences", i18n);
        Assert.DoesNotContain("/api/v1", i18n);
        var apiService = File.ReadAllText(Path.Combine(RepoRoot(), "web", "src", "app", "api.service.ts"));
        Assert.Contains("/api/app", apiService);
        Assert.DoesNotContain("/api/v1", apiService);
    }

    [Fact]
    public void Abp_WhenPersistenceModelInspected_ModuleInfrastructureProjectsOwnEntityConfigurations()
    {
        var dbContext = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "Persistence", "ErpDbContext.cs"));
        Assert.DoesNotContain("HasIndex(", dbContext);
        Assert.DoesNotContain("IsRowVersion(", dbContext);
        Assert.DoesNotContain("HasKey(", dbContext);
        Assert.Contains("IEnumerable<IErpModelConfiguration>", dbContext);
        Assert.True(File.Exists(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "Persistence", "ErpModelConfiguration.cs")));

        var modelConfigurations = new Dictionary<string, string>
        {
            ["Tenancy.Infrastructure"] = "TenancyModelConfiguration.cs",
            ["Identity.Infrastructure"] = "IdentityModelConfiguration.cs",
            ["Organization.Infrastructure"] = "OrganizationModelConfiguration.cs",
            ["Configuration.Infrastructure"] = "ConfigurationModelConfiguration.cs",
            ["Communication.Infrastructure"] = "CommunicationModelConfiguration.cs",
            ["Localization.Infrastructure"] = "LocalizationModelConfiguration.cs",
            ["Audit.Infrastructure"] = "AuditModelConfiguration.cs",
            ["Operations.Infrastructure"] = "OperationsModelConfiguration.cs",
            ["Integrations.Infrastructure"] = "IntegrationsModelConfiguration.cs",
            ["Legal.Infrastructure"] = "LegalModelConfiguration.cs"
        };
        foreach (var (module, file) in modelConfigurations)
        {
            var path = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{module}", "Persistence", file);
            Assert.True(File.Exists(path), $"Missing model configuration {path}");
            var moduleFile = Directory.GetFiles(Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{module}"), "*InfrastructureModule.cs").Single();
            Assert.Contains("IErpModelConfiguration", File.ReadAllText(moduleFile));
        }
        var migrator = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.DbMigrator", "Erp.DbMigrator.csproj"));
        Assert.Contains("Erp.Identity.Infrastructure.csproj", migrator);
        Assert.Contains("Erp.Tenancy.Infrastructure.csproj", migrator);
        Assert.Contains("Erp.Legal.Infrastructure.csproj", migrator);
    }

    [Fact]
    public void Abp_WhenLegacyConfigurationInspected_AppUsesOnlyCurrentConfigurationKeys()
    {
        var infra = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "ServiceCollectionExtensions.cs"));
        var apiSupport = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "ApiSupport.cs"));
        var coreSecurity = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Modules", "Erp.Core.Infrastructure", "SecurityAndCacheServices.cs"));
        foreach (var legacy in new[] { "ERPNET_DB_CONNECTION", "ERPNET_JWT_SIGNING_KEY", "ERPNET_DATA_PROTECTION_KEY", "Database:ConnectionString" })
        {
            Assert.DoesNotContain(legacy, infra);
            Assert.DoesNotContain(legacy, apiSupport);
            Assert.DoesNotContain(legacy, coreSecurity);
        }
        Assert.Contains("ConnectionStrings:Default must be configured", infra);
        Assert.Contains("Jwt:SigningKey must be configured", apiSupport);

        var envExample = File.ReadAllText(Path.Combine(RepoRoot(), ".env.example"));
        Assert.DoesNotContain("ERPNET_DB_CONNECTION", envExample);
        Assert.DoesNotContain("ERPNET_JWT_SIGNING_KEY", envExample);
        Assert.DoesNotContain("ERPNET_DATA_PROTECTION_KEY_PATH", envExample);
        Assert.Contains("ConnectionStrings__Default", envExample);
        Assert.Contains("Jwt__SigningKey", envExample);
        Assert.Contains("DataProtection__Key", envExample);

        var compose = File.ReadAllText(Path.Combine(RepoRoot(), "docker-compose.yml"));
        Assert.DoesNotContain("ERPNET_JWT_SIGNING_KEY", compose);
        Assert.Contains("Jwt__SigningKey", compose);
    }

    [Fact]
    public void Abp_WhenPersistenceRepositoriesInspected_LiveInCapabilityInfrastructureModules()
    {
        var repositoryFiles = new Dictionary<string, string>
        {
            ["Tenancy.Infrastructure"] = "TenancyRepositories.cs",
            ["Identity.Infrastructure"] = "IdentityRepositories.cs",
            ["Organization.Infrastructure"] = "OrganizationRepositories.cs",
            ["Configuration.Infrastructure"] = "ConfigurationRepositories.cs",
            ["Communication.Infrastructure"] = "CommunicationRepositories.cs",
            ["Localization.Infrastructure"] = "LocalizationRepositories.cs",
            ["Audit.Infrastructure"] = "AuditRepositories.cs",
            ["Workflow.Infrastructure"] = "WorkflowRepositories.cs",
            ["Documents.Infrastructure"] = "DocumentRepositories.cs",
            ["Operations.Infrastructure"] = "OperationsRepositories.cs",
            ["Integrations.Infrastructure"] = "IntegrationRepositories.cs",
            ["Legal.Infrastructure"] = "LegalRepositories.cs"
        };
        foreach (var (module, file) in repositoryFiles)
        {
            var path = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{module}", "Persistence", file);
            Assert.True(File.Exists(path), $"Missing repository persistence file {path}");
            var project = Path.Combine(RepoRoot(), "src", "Modules", $"Erp.{module}", $"Erp.{module}.csproj");
            var refs = XDocument.Load(project).Descendants("ProjectReference")
                .Select(x => x.Attribute("Include")?.Value ?? string.Empty).ToList();
            Assert.Contains(refs, r => r.Contains("Erp.Infrastructure"));
        }

        var sharedRepositories = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "Persistence", "Repositories.cs"));
        Assert.Contains("RepositoryBase", sharedRepositories);
        Assert.DoesNotContain("public sealed class UserRepository", sharedRepositories);
        Assert.DoesNotContain("public sealed class TenantRepository", sharedRepositories);
        Assert.DoesNotContain("public sealed class LegalRepository", sharedRepositories);

        var registration = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Infrastructure", "ServiceCollectionExtensions.cs"));
        Assert.DoesNotContain("AddScoped<IUserRepository", registration);
        Assert.DoesNotContain("AddScoped<ITenantRepository", registration);
        Assert.DoesNotContain("AddScoped<ILegalRepository", registration);
        var apiModule = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "ErpApiModule.cs"));
        foreach (var module in new[] { "Tenancy", "Organization", "Configuration", "Workflow", "Legal", "Integrations" })
            Assert.Contains($"Erp{module}InfrastructureModule", apiModule);
    }
}
