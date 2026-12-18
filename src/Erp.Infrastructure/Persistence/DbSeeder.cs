using System.Security.Cryptography;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Persistence;

public static partial class DbSeeder
{
    public static async Task SeedAsync(ErpDbContext db, IPasswordHasher hasher, IConfiguration config, CancellationToken ct = default)
    {
        if (await db.Permissions.AnyAsync(ct))
        {
            await SeedPlatformCatalogAsync(db, config, ct);
            await EnsureErrorLocalizationAsync(db, ct);
            await SeedDemoDataAsync(db, hasher, config, ct);
            await SeedDemoUsersEnhancementsAsync(db, hasher, config, ct);
            await SeedCrmCatalogAsync(db, ct);
            return;
        }

        var plans = new[]
        {
            new Plan { Code = "Standard", Name = "Standard", MaxUsers = 100, FeaturesJson = "[\"module:core.identity\",\"module:core.organization\",\"module:core.communication\",\"module:core.audit\",\"module:core.documents\",\"module:core.legal\"]", IsActive = true },
            new Plan { Code = "Enterprise", Name = "Enterprise", MaxUsers = 10000, FeaturesJson = "[\"module:core.identity\",\"module:core.organization\",\"module:core.communication\",\"module:core.audit\",\"module:core.documents\",\"module:core.legal\",\"module:hr.employees\"]", IsActive = true }
        };
        db.Plans.AddRange(plans);

        var allCodes = new[]
        {
            Permissions.TenantsManage, Permissions.UsersRead, Permissions.UsersManage, Permissions.InvitationsManage,
            Permissions.OrganizationRead, Permissions.OrganizationManage, Permissions.AuthorizationRead, Permissions.AuthorizationManage,
            Permissions.ConfigRead, Permissions.ConfigManage, Permissions.SecretsManage, Permissions.EmailQueueRead, Permissions.EmailQueueManage,
            Permissions.EmailProviderManage, Permissions.AuditRead, Permissions.SupportAccessManage, Permissions.DataGovernanceManage,
            Permissions.WorkflowRead, Permissions.WorkflowManage, Permissions.DocumentsRead, Permissions.DocumentsManage,
            Permissions.NumberingManage, Permissions.JobsManage, Permissions.IntegrationsManage, Permissions.EntitlementsManage,
            Permissions.LocalizationRead, Permissions.LocalizationManage, Permissions.LegalRead, Permissions.LegalManage,
            Permissions.ModulesManage, Permissions.ImportsManage, Permissions.ExportsManage
        };
        var permissions = allCodes.Select(code =>
        {
            var parts = code.Split('.');
            return new Permission { Code = code, Module = parts[0], Resource = parts.Length > 1 ? parts[1] : parts[0], Action = parts.Length > 2 ? parts[2] : "access", DescriptionKey = "permission." + code };
        }).ToList();
        db.Permissions.AddRange(permissions);

        var tenantPermissionIds = permissions.Where(p => !p.Code.StartsWith("platform.")).Select(p => p.Id).ToList();
        var allPermissionIds = permissions.Select(p => p.Id).ToList();
        var roles = new List<Role>
        {
            new() { Code = "PlatformAdministrator", Name = "Platform Administrator", TenantId = null, IsSystem = true },
            new() { Code = "TenantOwner", Name = "Tenant Owner", TenantId = null, IsSystem = true },
            new() { Code = "TenantAdministrator", Name = "Tenant Administrator", TenantId = null, IsSystem = true },
            new() { Code = "DemoAdministrator", Name = "Demo Administrator", TenantId = null, IsSystem = true },
            new() { Code = "Employee", Name = "Employee", TenantId = null, IsSystem = true }
        };
        db.Roles.AddRange(roles);
        foreach (var p in allPermissionIds) db.RolePermissions.Add(new RolePermission { RoleId = roles[0].Id, PermissionId = p });
        foreach (var p in tenantPermissionIds) db.RolePermissions.Add(new RolePermission { RoleId = roles[1].Id, PermissionId = p });
        foreach (var p in tenantPermissionIds) db.RolePermissions.Add(new RolePermission { RoleId = roles[2].Id, PermissionId = p });
        foreach (var p in tenantPermissionIds) db.RolePermissions.Add(new RolePermission { RoleId = roles[3].Id, PermissionId = p });
        foreach (var p in permissions.Where(p => p.Code is Permissions.UsersRead or Permissions.OrganizationRead or Permissions.DocumentsRead or Permissions.WorkflowRead or Permissions.LocalizationRead or Permissions.LegalRead))
            db.RolePermissions.Add(new RolePermission { RoleId = roles[4].Id, PermissionId = p.Id });

        var defs = new List<ConfigurationDefinition>
        {
            new() { Key = "Security:MinimumPasswordLength", DisplayNameKey = "config.passwordMinLength", DescriptionKey = "config.passwordMinLength.desc", DataType = "int", DefaultValue = "8", AllowedScopesCsv = "Platform", IsOverridable = false, IsMandatoryMinimum = true, Sensitivity = "Policy" },
            new() { Key = "Localization:DefaultLanguage", DisplayNameKey = "config.defaultLanguage", DescriptionKey = "config.defaultLanguage.desc", DataType = "string", DefaultValue = "bn-BD", AllowedScopesCsv = "Platform,Tenant,User", IsOverridable = true, ValidationPattern = "^(bn-BD|en)$" },
            new() { Key = "Pagination:DefaultPageSize", DisplayNameKey = "config.pageSize", DescriptionKey = "config.pageSize.desc", DataType = "int", DefaultValue = "20", AllowedScopesCsv = "Platform,Tenant,Branch,Module,User", IsOverridable = true },
            new() { Key = "Communication:EmailQueue:DispatchIntervalSeconds", DisplayNameKey = "config.emailDispatchInterval", DescriptionKey = "config.emailDispatchInterval.desc", DataType = "int", DefaultValue = "60", AllowedScopesCsv = "Platform", IsOverridable = false, IsMandatoryMinimum = true },
            new() { Key = "Platform:Jurisdiction:DefaultCountry", DisplayNameKey = "config.jurisdiction.country", DataType = "string", DefaultValue = "BD", AllowedScopesCsv = "Platform", IsOverridable = false },
            new() { Key = "Platform:Jurisdiction:DefaultCurrency", DisplayNameKey = "config.jurisdiction.currency", DataType = "string", DefaultValue = "BDT", AllowedScopesCsv = "Platform", IsOverridable = false },
            new() { Key = "Platform:Jurisdiction:DefaultTimeZone", DisplayNameKey = "config.jurisdiction.timezone", DataType = "string", DefaultValue = "Asia/Dhaka", AllowedScopesCsv = "Platform", IsOverridable = false },
            new() { Key = "Platform:Localization:DefaultLanguage", DisplayNameKey = "config.localization.defaultLanguage", DataType = "string", DefaultValue = "bn-BD", AllowedScopesCsv = "Platform,Tenant", IsOverridable = true },
            new() { Key = "Platform:Localization:FallbackLanguage", DisplayNameKey = "config.localization.fallbackLanguage", DataType = "string", DefaultValue = "en", AllowedScopesCsv = "Platform", IsOverridable = false },
            new() { Key = "Platform:Localization:SupportedLanguages", DisplayNameKey = "config.localization.supportedLanguages", DataType = "string", DefaultValue = "bn-BD,en", AllowedScopesCsv = "Platform,Tenant", IsOverridable = true }
        };
        db.ConfigurationDefinitions.AddRange(defs);

        var localizations = new Dictionary<string, (string bn, string en)>
        {
            ["app.title"] = ("ইআরপি কোর প্ল্যাটফর্ম", "ERP Core Platform"),
            ["auth.signIn"] = ("সাইন ইন", "Sign in"),
            ["auth.email"] = ("ইমেইল", "Email"),
            ["auth.password"] = ("পাসওয়ার্ড", "Password"),
            ["auth.language"] = ("ভাষা", "Language"),
            ["nav.dashboard"] = ("ড্যাশবোর্ড", "Dashboard"),
            ["nav.users"] = ("ব্যবহারকারী", "Users"),
            ["nav.organization"] = ("সংগঠন", "Organization"),
            ["nav.roles"] = ("ভূমিকা ও অনুমতি", "Roles & Permissions"),
            ["nav.configuration"] = ("কনফিগারেশন", "Configuration"),
            ["nav.emailQueue"] = ("ইমেইল সারি", "Email Queue"),
            ["nav.localization"] = ("স্থানীয়করণ", "Localization"),
            ["nav.legal"] = ("বাংলাদেশ আইনগত নিয়ম", "Bangladesh Legal Rules"),
            ["nav.importExport"] = ("বাল্ক আমদানি/রপ্তানি", "Bulk Import/Export"),
            ["nav.audit"] = ("অডিট", "Audit"),
            ["nav.modules"] = ("মডিউল", "Modules"),
            ["common.save"] = ("সংরক্ষণ", "Save"),
            ["common.cancel"] = ("বাতিল", "Cancel"),
            ["common.refresh"] = ("রিফ্রেশ", "Refresh"),
            ["common.loading"] = ("লোড হচ্ছে...", "Loading..."),
            ["dashboard.welcome"] = ("স্বাগতম", "Welcome"),
            ["dashboard.summary"] = ("প্ল্যাটফর্ম সারসংক্ষেপ", "Platform summary"),
            ["permission.platform.tenants.manage"] = ("টেন্যান্ট পরিচালনা", "Manage tenants"),
            ["permission.users.manage"] = ("ব্যবহারকারী পরিচালনা", "Manage users"),
            ["permission.organization.manage"] = ("সংগঠন পরিচালনা", "Manage organization"),
            ["error.VALIDATION_FAILED"] = ("ইনপুট যাচাই ব্যর্থ হয়েছে।", "Validation failed."),
            ["error.VALIDATION_REQUIRED"] = ("প্রয়োজনীয় তথ্য দেওয়া হয়নি।", "Required field is missing."),
            ["error.PERMISSION_DENIED"] = ("এই কাজের অনুমতি নেই।", "Permission denied."),
            ["error.FORBIDDEN"] = ("এই কাজের অনুমতি নেই।", "Forbidden."),
            ["error.NOT_FOUND"] = ("রিসোর্সটি পাওয়া যায়নি।", "Resource not found."),
            ["error.TENANT_MISMATCH"] = ("টেন্যান্ট প্রসঙ্গ মেলেনি।", "Tenant context mismatch."),
            ["error.LEGAL_REVIEW_REQUIRED"] = ("আইনগত পর্যালোচনা রেফারেন্স প্রয়োজন।", "Legal review reference is required."),
            ["error.LEGAL_MINIMUM_VIOLATION"] = ("বাংলাদেশের বাধ্যতামূলক আইনগত ন্যূনতমের নিচে মান নির্ধারণ করা যায় না।", "Value cannot be below the mandatory Bangladesh legal minimum."),
            ["error.MFA_REQUIRED"] = ("প্রশাসক অ্যাকাউন্টের জন্য MFA প্রয়োজন।", "MFA enrollment and verification is required for administrator accounts."),
            ["error.UNAUTHENTICATED"] = ("প্রমাণীকরণ প্রয়োজন।", "Authentication is required."),
            ["error.CONFLICT"] = ("বর্তমান অবস্থার সাথে সংঘর্ষ হয়েছে।", "Conflict with current state."),
            ["error.ACCOUNT_LOCKED"] = ("অ্যাকাউন্ট লক করা হয়েছে।", "Account is locked."),
            ["error.TEMPLATE_PLACEHOLDER_INVALID"] = ("টেমপ্লেট প্লেসহোল্ডার অবৈধ।", "Template placeholder is invalid."),
            ["error.SELF_APPROVAL_NOT_ALLOWED"] = ("নিজের অনুমোদন দেওয়া যাবে না।", "Self-approval is not allowed."),
            ["error.IDEMPOTENCY_CONFLICT"] = ("একই কী ভিন্ন অনুরোধে ব্যবহৃত হয়েছে।", "Idempotency key reused with a different request."),
            ["error.RATE_LIMIT_EXCEEDED"] = ("অনেক বেশি অনুরোধ পাঠানো হয়েছে।", "Too many requests.")
        };
        foreach (var kv in localizations)
        {
            db.LocalizationResources.Add(new LocalizationResource { Module = "Core", ResourceKey = kv.Key, Locale = "bn-BD", Version = 1, Text = kv.Value.bn, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
            db.LocalizationResources.Add(new LocalizationResource { Module = "Core", ResourceKey = kv.Key, Locale = "en", Version = 1, Text = kv.Value.en, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
        }

        var templates = new (string key, string subjectBn, string htmlBn, string textBn, string subjectEn, string htmlEn, string textEn)[]
        {
            ("Invite", "{{tenant}} — আমন্ত্রণ", "<p>স্বাগতম {{name}}, আপনি {{tenant}}-এ আমন্ত্রিত হয়েছেন। টোকেন: {{token}} (মেয়াদ {{expires}})।</p>", "স্বাগতম {{name}}, আপনি {{tenant}}-এ আমন্ত্রিত হয়েছেন। টোকেন: {{token}} (মেয়াদ {{expires}})।",
                "{{tenant}} — Invitation", "<p>Welcome {{name}}, you are invited to {{tenant}}. Token: {{token}} (expires {{expires}}).</p>", "Welcome {{name}}, you are invited to {{tenant}}. Token: {{token}} (expires {{expires}})."),
            ("PasswordRecovery", "{{tenant}} — পাসওয়ার্ড পুনরুদ্ধার", "<p>পাসওয়ার্ড পুনরুদ্ধারের টোকেন: {{token}} (মেয়াদ {{expires}})।</p>", "পাসওয়ার্ড পুনরুদ্ধারের টোকেন: {{token}} (মেয়াদ {{expires}})।",
                "{{tenant}} — Password recovery", "<p>Password recovery token: {{token}} (expires {{expires}}).</p>", "Password recovery token: {{token}} (expires {{expires}})."),
            ("TestEmail", "{{tenant}} — পরীক্ষামূলক ইমেইল", "<p>এটি একটি পরীক্ষামূলক ইমেইল। সময়: {{time}}</p>", "এটি একটি পরীক্ষামূলক ইমেইল। সময়: {{time}}",
                "{{tenant}} — Test email", "<p>This is a test email. Time: {{time}}</p>", "This is a test email. Time: {{time}}")
        };
        foreach (var t in templates)
        {
            db.NotificationTemplates.Add(new NotificationTemplate { Module = "Core", TemplateKey = t.key, Locale = "bn-BD", Version = 1, SubjectTemplate = t.subjectBn, HtmlTemplate = t.htmlBn, TextTemplate = t.textBn, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
            db.NotificationTemplates.Add(new NotificationTemplate { Module = "Core", TemplateKey = t.key, Locale = "en", Version = 1, SubjectTemplate = t.subjectEn, HtmlTemplate = t.htmlEn, TextTemplate = t.textEn, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
        }

        var moduleIds = new[] { "core.tenant", "core.identity", "core.organization", "core.authorization", "core.configuration", "core.communication", "core.audit", "core.workflow", "core.documents", "core.api", "core.localization", "core.legal", "core.caching", "core.bulk", "core.modules" };
        foreach (var moduleId in moduleIds)
        {
            var manifest = new ModuleManifest
            {
                ModuleId = moduleId,
                DisplayName = moduleId,
                Version = "1.0.0",
                CoreCompatibilityRange = ">=1.0.0 <2.0.0",
                Permissions = [],
                NavigationKeys = ["nav." + moduleId.Split('.')[1]],
                ConfigurationKeys = [],
                LocalizationLocales = ["bn-BD", "en"],
                LegalPolicyHooks = moduleId == "core.legal" ? ["BD-LABOUR"] : [],
                Jobs = [],
                Events = [],
                Migrations = ["0001"],
                EntitlementFeatureKey = "module:" + moduleId,
                DataOwnership = moduleId
            };
            db.ModuleRegistrations.Add(new ModuleRegistration
            {
                ModuleId = moduleId,
                DisplayName = moduleId,
                Version = "1.0.0",
                CoreCompatibilityRange = ">=1.0.0 <2.0.0",
                ManifestJson = System.Text.Json.JsonSerializer.Serialize(manifest),
                IsEnabledByDefault = true,
                RegisteredAtUtc = DateTime.UtcNow
            });
        }

        var leaveSet = new BangladeshLegalRuleSet { Code = "BD-LABOUR-ANNUAL-LEAVE", Jurisdiction = "BD", LegalSourceTitle = "Bangladesh Labour Act, 2006 (Act No. XLII of 2006) as amended; Bangladesh Labour Rules, 2015 as amended", Name = "Annual Leave Minimum", Status = "Active" };
        var overtimeSet = new BangladeshLegalRuleSet { Code = "BD-LABOUR-OVERTIME", Jurisdiction = "BD", LegalSourceTitle = "Bangladesh Labour Act, 2006 (Act No. XLII of 2006) as amended; Bangladesh Labour Rules, 2015 as amended", Name = "Overtime Minimum Multiplier", Status = "Active" };
        db.BangladeshLegalRuleSets.AddRange(leaveSet, overtimeSet);
        db.BangladeshLegalRuleVersions.AddRange(
            new BangladeshLegalRuleVersion { RuleSetId = leaveSet.Id, Version = 1, EffectiveFrom = new DateOnly(2026, 1, 1), Status = "PendingLegalReview", ParametersJson = "{\"annualLeaveDaysMin\":20}", LabelsJson = "{\"en\":\"Annual leave minimum 20 days\",\"bn-BD\":\"বার্ষিক ছুটি ন্যূনতম ২০ দিন\"}", CreatedAtUtc = DateTime.UtcNow },
            new BangladeshLegalRuleVersion { RuleSetId = overtimeSet.Id, Version = 1, EffectiveFrom = new DateOnly(2026, 1, 1), Status = "PendingLegalReview", ParametersJson = "{\"overtimeRateMultiplierMin\":2}", LabelsJson = "{\"en\":\"Overtime minimum multiplier 2x\",\"bn-BD\":\"ওভারটাইম ন্যূনতম দ্বিগুণ\"}", CreatedAtUtc = DateTime.UtcNow });
        db.StatutoryTemplates.AddRange(
            new StatutoryTemplate { Jurisdiction = "BD", TemplateKey = "StatutoryNotice", Locale = "bn-BD", Version = 1, Title = "বিধিবদ্ধ নোটিশ", BodyTemplate = "প্রাপক: {{name}}\nতারিখ: {{date}}\nবিষয়: {{subject}}", Status = "Draft", EffectiveFrom = new DateOnly(2026, 1, 1), CreatedAtUtc = DateTime.UtcNow },
            new StatutoryTemplate { Jurisdiction = "BD", TemplateKey = "StatutoryNotice", Locale = "en", Version = 1, Title = "Statutory Notice", BodyTemplate = "Recipient: {{name}}\nDate: {{date}}\nSubject: {{subject}}", Status = "Draft", EffectiveFrom = new DateOnly(2026, 1, 1), CreatedAtUtc = DateTime.UtcNow });
        db.RetentionPolicies.AddRange(
            new RetentionPolicy { TenantId = null, DataCategory = "Audit", RetentionDays = 365, UpdatedAtUtc = DateTime.UtcNow },
            new RetentionPolicy { TenantId = null, DataCategory = "Documents", RetentionDays = 365, UpdatedAtUtc = DateTime.UtcNow });

        await db.SaveChangesAsync(ct);
        await EnsureErrorLocalizationAsync(db, ct);

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@erp.local";
        var adminPassword = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
            adminPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)) + "aA1!";
        if (!await db.Users.AnyAsync(u => u.NormalizedEmail == adminEmail.ToUpperInvariant(), ct))
        {
            db.Users.Add(new User
            {
                Email = adminEmail,
                NormalizedEmail = adminEmail.ToUpperInvariant(),
                DisplayName = "Platform Administrator",
                PasswordHash = hasher.Hash(adminPassword),
                PreferredLanguage = "en",
                Status = "Active",
                IsPlatformAdmin = true,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }

        if (config.GetValue("Seed:DemoTenant", false))
        {
            var demoPass = config["Seed:DemoPassword"];
            if (!string.IsNullOrWhiteSpace(demoPass))
            {
                var tenant = new Tenant { Code = "DEMO", Name = "Demo Company Ltd.", LegalName = "Demo Company Limited", Status = "Active", PlanCode = "Standard", MaxUsers = 100, Country = "BD", Currency = "BDT", TimeZone = "Asia/Dhaka", DefaultLanguage = "bn-BD", SupportedLanguages = "bn-BD,en", ProvisioningHistoryJson = "[{\"status\":\"Active\",\"action\":\"demo-seed\"}]", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
                db.Tenants.Add(tenant);
                db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tenant.Id, PlanCode = "Standard", MaxUsers = 100, FeaturesJson = "[]", Status = "Active", EffectiveFromUtc = DateTime.UtcNow });
                db.TenantDomains.Add(new TenantDomain { TenantId = tenant.Id, Domain = "demo.erp.local" });
                var demoEmail = config["Seed:DemoEmail"] ?? "demo@erp.local";
                var demoUser = new User { Email = demoEmail, NormalizedEmail = demoEmail.ToUpperInvariant(), DisplayName = "Demo Administrator", PasswordHash = hasher.Hash(demoPass), PreferredLanguage = "en", Status = "Active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
                db.Users.Add(demoUser);
                var membership = new TenantMembership { TenantId = tenant.Id, UserId = demoUser.Id, Status = "Active", JoinedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
                db.TenantMemberships.Add(membership);
                var demoRole = roles.First(r => r.Code == "DemoAdministrator");
                db.RoleAssignments.Add(new RoleAssignment { TenantId = tenant.Id, MembershipId = membership.Id, RoleId = demoRole.Id, DataScope = "AllTenant" });
                db.OrganizationUnits.AddRange(
                    new OrganizationUnit { TenantId = tenant.Id, Type = "Branch", Code = "DHK", Name = "Dhaka Head Office" },
                    new OrganizationUnit { TenantId = tenant.Id, Type = "Department", Code = "HR", Name = "Human Resources" });
                db.EmailProviderConfigurations.Add(new EmailProviderConfiguration { TenantId = tenant.Id, Host = "capture.local", Port = 587, UseTls = true, Username = "demo", FromAddress = "no-reply@demo.local", FromName = "Demo Company", ReplyTo = "no-reply@demo.local", IsActive = true, IsDefault = true });
                db.FeatureEntitlements.AddRange(moduleIds.Select(id => new FeatureEntitlement { TenantId = tenant.Id, FeatureKey = "module:" + id, IsEnabled = true, Source = "Plan" }));
            }
        }
        await db.SaveChangesAsync(ct);
        await SeedPlatformCatalogAsync(db, config, ct);
        await SeedDemoDataAsync(db, hasher, config, ct);
        await SeedDemoUsersEnhancementsAsync(db, hasher, config, ct);
        await SeedCrmCatalogAsync(db, ct);
    }
}
