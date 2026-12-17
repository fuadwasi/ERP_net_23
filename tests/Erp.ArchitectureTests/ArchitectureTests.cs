using System.Reflection;
using System.Xml.Linq;
using Erp.Application;
using Erp.Domain.Entities;
using Xunit;

namespace Erp.ArchitectureTests;

public class ArchitectureTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erp.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found");
    }

    private static IEnumerable<string> SourceFiles(string relativeDir) => Directory.EnumerateFiles(Path.Combine(RepoRoot(), relativeDir), "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains("Migrations"));

    private static XDocument Csproj(string relative) => XDocument.Load(Path.Combine(RepoRoot(), relative));

    [Fact]
    public void Architecture_WhenDependencyViolationDetected_FailsBuild()
    {
        foreach (var file in new[] { "src/Erp.Domain/Erp.Domain.csproj", "src/Erp.Application/Erp.Application.csproj" })
        {
            var doc = Csproj(file);
            var refs = doc.Descendants("ProjectReference").Select(x => x.Attribute("Include")?.Value ?? "").ToList();
            Assert.DoesNotContain(refs, r => r.Contains("Infrastructure") || r.Contains("Erp.Api"));
            var packages = doc.Descendants("PackageReference").Select(x => x.Attribute("Include")?.Value ?? "").ToList();
            Assert.DoesNotContain(packages, p => p.Contains("EntityFrameworkCore") || p.Contains("SqlServer") || p.Contains("AspNetCore"));
        }
        Assert.DoesNotContain(typeof(Tenant).Assembly.GetReferencedAssemblies(), a => a.Name?.Contains("EntityFrameworkCore") == true || a.Name?.Contains("Infrastructure") == true);
        Assert.DoesNotContain(typeof(TenantService).Assembly.GetReferencedAssemblies(), a => a.Name?.Contains("EntityFrameworkCore") == true || a.Name?.Contains("Infrastructure") == true || a.Name?.Contains("Erp.Api") == true);
    }

    [Fact]
    public void Architecture_WhenApiInspected_NoDbContextLeakage()
    {
        var apiAssembly = typeof(Program).Assembly;
        foreach (var type in apiAssembly.GetTypes())
            foreach (var member in type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var memberType = member switch { FieldInfo f => f.FieldType, PropertyInfo p => p.PropertyType, MethodInfo m => m.ReturnType, _ => null };
                Assert.DoesNotContain("ErpDbContext", memberType?.FullName ?? "");
                if (member is MethodInfo mi)
                    Assert.DoesNotContain(mi.GetParameters(), p => (p.ParameterType.FullName ?? "").Contains("ErpDbContext"));
                if (member is ConstructorInfo ci)
                    Assert.DoesNotContain(ci.GetParameters(), p => (p.ParameterType.FullName ?? "").Contains("ErpDbContext"));
            }
        var apiFiles = Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src/Erp.Api"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains("obj") && !f.Contains("bin"));
        foreach (var file in apiFiles)
            Assert.DoesNotContain("DbContext", File.ReadAllText(file));
    }

    [Fact]
    public void Architecture_WhenApplicationInspected_NoDbContextOrEfUsage()
    {
        foreach (var file in SourceFiles("src/Erp.Application"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("DbContext", text);
            Assert.DoesNotContain("Microsoft.EntityFrameworkCore", text);
            Assert.DoesNotContain("IMemoryCache", text);
        }
    }

    [Fact]
    public void Architecture_WhenSmtpReferenceOutsideAdapter_Detected()
    {
        var forbidden = new[] { "SmtpClient", "MailKit", "System.Net.Mail", "FluentEmail" };
        foreach (var file in SourceFiles("src"))
        {
            if (file.EndsWith("EmailInfrastructure.cs", StringComparison.Ordinal)) continue;
            var text = File.ReadAllText(file);
            foreach (var token in forbidden) Assert.DoesNotContain(token, text);
        }
    }

    [Fact]
    public void Architecture_WhenDirectCacheUsageOutsideImplementation_Detected()
    {
        foreach (var file in SourceFiles("src"))
        {
            var text = File.ReadAllText(file);
            if (file.EndsWith("SecurityAndCacheServices.cs", StringComparison.Ordinal)) continue;
            Assert.DoesNotContain("IMemoryCache", text);
            Assert.DoesNotContain("MemoryCacheEntryOptions", text);
        }
        // caching implementation itself contains IMemoryCache confinement
        Assert.Contains("IMemoryCache", File.ReadAllText(Path.Combine(RepoRoot(), "src/Modules/Erp.Core.Infrastructure/SecurityAndCacheServices.cs")));
    }

    [Fact]
    public void Architecture_WhenRepositoryPatternInspected_NoGenericRepositoryLeaksQueryable()
    {
        var appAssembly = typeof(IUnitOfWork).Assembly;
        var infraAssembly = typeof(Erp.Infrastructure.Persistence.ErpDbContext).Assembly;
        foreach (var asm in new[] { appAssembly, infraAssembly })
            Assert.DoesNotContain(asm.GetTypes(), t => t.IsGenericTypeDefinition && t.Name == "IRepository`1");
        Assert.Contains(appAssembly.GetTypes(), t => t.Name == "ITenantRepository");
        Assert.Contains(appAssembly.GetTypes(), t => t.Name == "IUserRepository");
        Assert.DoesNotContain(appAssembly.GetTypes().SelectMany(t => t.GetMethods()), m => (m.ReturnType.FullName ?? "").Contains("IQueryable"));
        // EF Core implementations live in Infrastructure only
        Assert.NotNull(infraAssembly.GetType("Erp.Infrastructure.Persistence.ErpDbContext"));
        Assert.DoesNotContain(typeof(Tenant).Assembly.GetTypes(), t => t.Name == "ErpDbContext");
        // Unit of Work abstraction exists
        Assert.NotNull(appAssembly.GetType("Erp.Application.IUnitOfWork"));
    }

    [Fact]
    public void Architecture_WhenScanForHardcodedLabourRules_FindsNone()
    {
        var forbidden = new[] { "annualLeaveDaysMin", "overtimeRateMultiplierMin", "Bangladesh Labour Act 2006" };
        foreach (var dir in new[] { "src/Erp.Domain", "src/Erp.Application" })
            foreach (var file in SourceFiles(dir))
            {
                var text = File.ReadAllText(file);
                foreach (var token in forbidden) Assert.DoesNotContain(token, text);
            }
    }

    [Fact]
    public void Architecture_WhenDirectCacheOrHardcodedStringUsed_Detected()
    {
        // user-visible labels in Angular components must go through i18n keys
        var webDir = Path.Combine(RepoRoot(), "web/src/app");
        foreach (var file in Directory.EnumerateFiles(webDir, "*.ts"))
        {
            var text = File.ReadAllText(file);
            if (text.Contains("template:", StringComparison.OrdinalIgnoreCase) || text.Contains("templateUrl", StringComparison.OrdinalIgnoreCase))
            {
                // all human labels are referenced via i18n.t; raw interpolation displays backend data only
                if (text.Contains("db-") || text.Contains("<h1") || text.Contains("<h2")) Assert.Contains("i18n.t(", text);
            }
        }
        var i18n = File.ReadAllText(Path.Combine(webDir, "i18n.service.ts"));
        Assert.Contains("'bn-BD'", i18n);
        Assert.Contains("en:", i18n);
        Assert.Contains("translations", i18n);
        // no direct IMemoryCache leakage in API or Application
        foreach (var file in SourceFiles("src/Erp.Api")) Assert.DoesNotContain("IMemoryCache", File.ReadAllText(file));
        foreach (var file in SourceFiles("src/Erp.Application")) Assert.DoesNotContain("IMemoryCache", File.ReadAllText(file));
    }

    [Fact]
    public void Architecture_WhenErpScreensInspected_UseGeneratedAbpProxiesInsteadOfLegacyGenericApi()
    {
        var appDir = Path.Combine(RepoRoot(), "web", "src", "app");
        var screens = new[] { "dashboard.component.ts", "admin-section.component.ts", "platform.component.ts", "auth-pages.component.ts", "erp-header-controls.component.ts" };
        foreach (var file in screens)
        {
            var text = File.ReadAllText(Path.Combine(appDir, file));
            Assert.DoesNotContain("this.api.get(", text);
            Assert.DoesNotContain("this.api.post(", text);
            Assert.DoesNotContain("this.api.put(", text);
            Assert.DoesNotContain("this.api.delete(", text);
            Assert.DoesNotContain("this.api.upload(", text);
            Assert.DoesNotContain("this.api.download(", text);
            Assert.Contains("./proxy/api/", text);
        }
        foreach (var file in Directory.EnumerateFiles(appDir, "*.component.ts"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("this.api.get(", text);
            Assert.DoesNotContain("this.api.post(", text);
            Assert.DoesNotContain("this.api.put(", text);
            Assert.DoesNotContain("this.api.delete(", text);
        }
        Assert.True(File.Exists(Path.Combine(appDir, "erp-auth.interceptor.ts")));
    }

    [Fact]
    public void Architecture_WhenOpenIddictAdapterInspected_DelegatesToExistingAuthService()
    {
        var adapter = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "EndpointsOpenIddict.cs"));
        var pipeline = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "OpenIddictServerPipeline.cs"));
        Assert.Contains("authService.LoginAsync(", pipeline);
        Assert.Contains("authService.RefreshAsync(", pipeline);
        Assert.Contains("AddOpenIddict()", pipeline);
        Assert.Contains("AddEphemeralSigningKey()", pipeline);
        Assert.Contains("OpenIddictConstants", pipeline);
        Assert.Contains("/connect/token", pipeline);
        Assert.Contains("/.well-known/openid-configuration", pipeline);
        var program = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Erp.Api", "Program.cs"));
        Assert.Contains("UseForwardedHeaders", program);
        Assert.Contains("svc.RevokeByRefreshTokenAsync(", adapter);
        Assert.Contains("/connect/revocation", adapter);
        // The adapter and pipeline must not reimplement credential verification or MFA logic.
        foreach (var source in new[] { adapter, pipeline })
        {
            Assert.DoesNotContain("PasswordHasher", source);
            Assert.DoesNotContain("TotpHelper", source);
            Assert.DoesNotContain("MfaSecretProtected", source);
        }
    }

    [Fact]
    public void Architecture_WhenModuleManifestDefined_HasLocalizationAndLegalHooks()
    {
        var props = typeof(ModuleManifest).GetProperties().Select(p => p.Name).ToList();
        Assert.Contains("ModuleId", props);
        Assert.Contains("Version", props);
        Assert.Contains("CoreCompatibilityRange", props);
        Assert.Contains("LocalizationLocales", props);
        Assert.Contains("LegalPolicyHooks", props);
        Assert.Contains("ConfigurationKeys", props);
        Assert.Contains("Jobs", props);
        Assert.Contains("Events", props);
        Assert.Contains("Migrations", props);
        Assert.Contains("EntitlementFeatureKey", props);
        Assert.Contains("DataOwnership", props);
    }

    [Fact]
    public void UnitTests_WhenExecuted_TouchNoExternalDependency()
    {
        var csproj = Csproj("tests/Erp.UnitTests/Erp.UnitTests.csproj");
        var refs = csproj.Descendants("ProjectReference").Select(x => x.Attribute("Include")?.Value ?? "").ToList();
        Assert.DoesNotContain(refs, r => r.Contains("Infrastructure") || r.Contains("Erp.Api"));
        var packages = csproj.Descendants("PackageReference").Select(x => x.Attribute("Include")?.Value ?? "").ToList();
        Assert.DoesNotContain(packages, p => p.Contains("SqlServer") || p.Contains("EntityFrameworkCore") || p.Contains("AspNetCore"));
        foreach (var file in Directory.EnumerateFiles(Path.Combine(RepoRoot(), "tests/Erp.UnitTests"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("obj") && !f.Contains("bin")))
        {
            var text = File.ReadAllText(file);
            foreach (var forbidden in new[] { "ErpDbContext", "SqlConnection", "HttpClient", "SmtpClient", "File.ReadAllText", "File.WriteAllText" })
                Assert.DoesNotContain(forbidden, text);
        }
    }

    [Fact]
    public void Architecture_WhenLegalContractsRequired_AreImplemented()
    {
        Assert.True(typeof(IStatutoryCalendarProvider).IsAssignableFrom(typeof(LegalService)));
        Assert.True(typeof(IStatutoryTemplateProvider).IsAssignableFrom(typeof(LegalService)));
        Assert.True(typeof(ILegalMinimumPolicyValidator).IsAssignableFrom(typeof(LegalService)));
        var sourceFiles = Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains("Migrations"))
            .ToList();
        foreach (var name in new[] { "AuthorizationService.cs", "TenantService.cs", "ModuleRegistry.cs", "OperationsService.cs", "CommunicationService.cs" })
        {
            var file = sourceFiles.SingleOrDefault(f => Path.GetFileName(f) == name);
            Assert.False(file is null, $"Expected source file {name} in src/");
            Assert.Contains("GetOrCreateAsync", File.ReadAllText(file!));
        }
    }

    [Fact]
    public void Architecture_WhenSecretReferencesModelInspected_NoPlaintextSecretProperties()
    {
        var props = typeof(SecretReference).GetProperties().Select(p => p.Name).ToList();
        Assert.DoesNotContain("Value", props);
        Assert.DoesNotContain("Secret", props);
        Assert.Contains("MaskedHint", props);
        var providerProps = typeof(EmailProviderConfiguration).GetProperties().Select(p => p.Name).ToList();
        Assert.DoesNotContain("Password", providerProps);
        Assert.Contains("SecretReferenceId", providerProps);
        var queueProps = typeof(EmailQueueMessage).GetProperties().Select(p => p.Name).ToList();
        Assert.Contains("RowVersion", queueProps);
        Assert.Contains("LockOwner", queueProps);
        Assert.Contains("LockLeaseExpiresAtUtc", queueProps);
        Assert.Contains("IdempotencyKey", queueProps);
        Assert.Contains("CreatedByUserId", queueProps);
        Assert.Contains("ScheduledForUtc", queueProps);
        Assert.Contains("NextAttemptAtUtc", queueProps);
    }

    [Fact]
    public void Architecture_WhenDataModelInspected_QueueAndLegalAndCacheTablesExist()
    {
        var dbContextType = typeof(Erp.Infrastructure.Persistence.ErpDbContext);
        var sets = dbContextType.GetProperties().Select(p => p.Name).ToHashSet();
        foreach (var required in new[] { "EmailQueueMessages", "EmailDeliveryAttempts", "EmailSuppressions", "LocalizationResources", "NotificationTemplates", "AuditEvents", "BangladeshLegalRuleSets", "BangladeshLegalRuleVersions", "StatutoryCalendars", "StatutoryHolidays", "StatutoryTemplates", "LegalReviewSignoffs", "CacheVersionStamps", "SupportAccessGrants", "ImportBatches", "ExportRequests", "IdempotencyRecords", "Plans", "PasswordRecoveryTokens", "DataAccessPolicies" })
            Assert.Contains(required, sets);
    }
}
