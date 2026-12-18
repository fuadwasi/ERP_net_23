using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Persistence;

public static partial class DbSeeder
{
    public static async Task SeedPlatformCatalogAsync(ErpDbContext db, IConfiguration config, CancellationToken ct = default)
    {
        // Countries and states are seeded from nopCommerce 5.00 ISO-3166 data and state list.
        if (!await db.Countries.IgnoreQueryFilters().AnyAsync(ct))
        {
            var assembly = typeof(DbSeeder).Assembly;
            using var stream = assembly.GetManifestResourceStream("Erp.Infrastructure.Persistence.SeedData.country-states.json");
            if (stream is not null)
            {
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var countries = new List<Country>();
                var codeToId = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in doc.RootElement.GetProperty("countries").EnumerateArray())
                {
                    var code = c.GetProperty("code").GetString() ?? string.Empty;
                    var country = new Country
                    {
                        Code = code,
                        Name = c.GetProperty("name").GetString() ?? code,
                        NameBn = c.GetProperty("nameBn").GetString() ?? code,
                        ThreeLetterCode = c.GetProperty("threeLetterCode").GetString() ?? string.Empty,
                        NumericCode = c.GetProperty("numericCode").GetInt32(),
                        Published = c.GetProperty("published").GetBoolean(),
                        DisplayOrder = c.GetProperty("displayOrder").GetInt32()
                    };
                    countries.Add(country);
                    codeToId[code] = country.Id;
                }
                var states = new List<StateProvince>();
                foreach (var s in doc.RootElement.GetProperty("states").EnumerateArray())
                {
                    var cc = s.GetProperty("countryCode").GetString() ?? string.Empty;
                    if (!codeToId.TryGetValue(cc, out var countryId)) continue;
                    states.Add(new StateProvince
                    {
                        CountryId = countryId,
                        Name = s.GetProperty("name").GetString() ?? string.Empty,
                        NameEn = s.GetProperty("nameEn").GetString() ?? string.Empty,
                        NameBn = s.GetProperty("nameBn").GetString() ?? string.Empty,
                        Abbreviation = s.GetProperty("abbreviation").GetString() ?? string.Empty,
                        Published = s.GetProperty("published").GetBoolean(),
                        DisplayOrder = s.GetProperty("displayOrder").GetInt32()
                    });
                }
                db.Countries.AddRange(countries);
                db.StateProvinces.AddRange(states);
            }
        }
        if (!await db.LanguagePacks.AnyAsync(ct))
        {
            db.LanguagePacks.AddRange(
                new LanguagePack { Code = "en", Name = "English", NativeName = "English", IsActive = true, IsRtl = false },
                new LanguagePack { Code = "bn-BD", Name = "Bangla (Bangladesh)", NativeName = "বাংলা", IsActive = true, IsRtl = false });
        }

        // Ensure new platform configuration definitions exist for existing and clean databases.
        if (!await db.ConfigurationDefinitions.AnyAsync(d => d.Key == "Auth:RememberMeDays", ct))
        {
            db.ConfigurationDefinitions.Add(new ConfigurationDefinition
            {
                Key = "Auth:RememberMeDays", DisplayNameKey = "config.auth.rememberMeDays", DescriptionKey = "config.auth.rememberMeDays.desc",
                DataType = "int", DefaultValue = "30", AllowedScopesCsv = "Platform", IsOverridable = false, IsMandatoryMinimum = true, ValidationPattern = "^[0-9]+$", Sensitivity = "Policy"
            });
        }
        if (!await db.ConfigurationDefinitions.AnyAsync(d => d.Key == "UI:Theme", ct))
        {
            db.ConfigurationDefinitions.Add(new ConfigurationDefinition
            {
                Key = "UI:Theme", DisplayNameKey = "config.ui.theme", DescriptionKey = "config.ui.theme.desc",
                DataType = "string", DefaultValue = "warm", AllowedScopesCsv = "Platform", IsOverridable = false, IsMandatoryMinimum = false, Sensitivity = "Public"
            });
        }

        // Seed initial platform admin MFA code from server-only environment configuration; never hardcoded in source.
        if (!await db.PlatformMfaCodes.AnyAsync(c => c.IsActive, ct))
        {
            var enabled = config.GetValue("Security:Testing:FixedMfaCodeEnabled", false);
            var raw = config["Security:Testing:FixedMfaCode"];
            if (enabled && !string.IsNullOrWhiteSpace(raw) && raw.Length == 6 && raw.All(char.IsDigit))
            {
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
                db.PlatformMfaCodes.Add(new PlatformMfaCode { CodeHash = hash, Label = "Initial platform admin code", IsActive = true });
            }
        }

        // Map the two provisioned public domains to the demo tenants when those tenants exist.
        var demo = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO", ct);
        var demo2 = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO2", ct);
        await EnsureTenantDomainAsync(db, demo?.Id, "demo.erp.radiowavehub.com", ct);
        await EnsureTenantDomainAsync(db, demo2?.Id, "demo1.erp.radiowavehub.com", ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureTenantDomainAsync(ErpDbContext db, Guid? tenantId, string domain, CancellationToken ct)
    {
        if (!tenantId.HasValue) return;
        if (await db.TenantDomains.IgnoreQueryFilters().AnyAsync(d => d.Domain == domain, ct)) return;
        db.TenantDomains.Add(new TenantDomain { TenantId = tenantId.Value, Domain = domain });
    }

    public static async Task SeedDemoUsersEnhancementsAsync(ErpDbContext db, IPasswordHasher hasher, IConfiguration config, CancellationToken ct = default)
    {
        if (!config.GetValue("Seed:DemoTenant", false)) return;
        var demoPass = config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(demoPass)) return;
        var demo = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO", ct);
        var demo2 = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO2", ct);
        if (demo is null) return;
        var demoEmail = config["Seed:DemoEmail"] ?? "demo@erp.local";
        var demo2Email = "demo2@erp.local";
        await EnsureUserPhoneAsync(db, demoEmail, "+8801711000000", ct);
        await EnsureUserPhoneAsync(db, demo2Email, "+8801811000000", ct);
        await EnsureUserPhoneAsync(db, config["Seed:AdminEmail"] ?? "admin@erp.local", "+8801700000000", ct);

        // DEMO tenant: one user per tenant role plus realistic Bangladeshi employees.
        await EnsureDemoUserAsync(db, hasher, demo, "TenantOwner", config["Seed:DemoOwnerEmail"] ?? "tanvir.ahmed@erp.local", "Tanvir Ahmed", "+8801711000001", demoPass, "DEMO-EMP-101", "DHK", ct);
        await EnsureDemoUserAsync(db, hasher, demo, "TenantAdministrator", config["Seed:DemoTenantAdminEmail"] ?? "farhana.akter@erp.local", "Farhana Akter", "+8801711000002", demoPass, "DEMO-EMP-102", "HR", ct);
        await EnsureDemoUserAsync(db, hasher, demo, "DemoAdministrator", demoEmail, "Ayesha Rahman", "+8801711000000", null, "DEMO-EMP-100", "DHK", ct);
        await EnsureDemoUserAsync(db, hasher, demo, "Employee", config["Seed:DemoEmployee1Email"] ?? "mahmudul.hasan@erp.local", "Mahmudul Hasan", "+8801711000003", demoPass, "DEMO-EMP-103", "IT", ct);
        await EnsureDemoUserAsync(db, hasher, demo, "Employee", config["Seed:DemoEmployee2Email"] ?? "nusrat.jahan@erp.local", "Nusrat Jahan", "+8801711000004", demoPass, "DEMO-EMP-104", "FIN", ct);

        // DEMO2 tenant: one user per tenant role plus employees.
        if (demo2 is not null)
        {
            await EnsureDemoUserAsync(db, hasher, demo2, "TenantOwner", demo2Email, "Rafiqul Islam", "+8801811000000", null, "DEMO2-EMP-100", "CTG", ct);
            await EnsureDemoUserAsync(db, hasher, demo2, "TenantAdministrator", config["Seed:Demo2AdminEmail"] ?? "sabbir.rahman@erp.local", "Sabbir Rahman", "+8801811000001", demoPass, "DEMO2-EMP-101", "CTG", ct);
            await EnsureDemoUserAsync(db, hasher, demo2, "DemoAdministrator", config["Seed:Demo2DemoAdminEmail"] ?? "tasnim.chowdhury@erp.local", "Tasnim Chowdhury", "+8801811000002", demoPass, "DEMO2-EMP-102", "CTG", ct);
            await EnsureDemoUserAsync(db, hasher, demo2, "Employee", config["Seed:Demo2Employee1Email"] ?? "mehedi.hasan@erp.local", "Mehedi Hasan", "+8801811000003", demoPass, "DEMO2-EMP-103", "CTG", ct);
            await EnsureDemoUserAsync(db, hasher, demo2, "Employee", config["Seed:Demo2Employee2Email"] ?? "sadia.islam@erp.local", "Sadia Islam", "+8801811000004", demoPass, "DEMO2-EMP-104", "CTG", ct);
        }
        await db.SaveChangesAsync(ct);
        await EnsureTenantDomainAsync(db, demo?.Id, "demo.erp.radiowavehub.com", ct);
        await EnsureTenantDomainAsync(db, demo2?.Id, "demo1.erp.radiowavehub.com", ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureUserPhoneAsync(ErpDbContext db, string email, string phone, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        if (user is not null && string.IsNullOrWhiteSpace(user.PhoneNumber)) { user.PhoneNumber = phone; }
    }

    private static async Task EnsureDemoUserAsync(ErpDbContext db, IPasswordHasher hasher, Tenant tenant, string roleCode, string email,
        string displayName, string phone, string? password, string? employeeRef, string? orgUnitCode, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        if (user is null)
        {
            user = new User
            {
                Email = email.Trim(),
                NormalizedEmail = normalized,
                DisplayName = displayName,
                PhoneNumber = phone,
                EmployeeId = employeeRef,
                PreferredLanguage = "en",
                Status = "Active",
                PasswordHash = hasher.Hash(password ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)) + "aA1!"),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
            db.Users.Add(user);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(user.PhoneNumber)) user.PhoneNumber = phone;
            if (string.IsNullOrWhiteSpace(user.EmployeeId) && employeeRef is not null) user.EmployeeId = employeeRef;
            if (password is not null && user.Email.StartsWith("tanvir", StringComparison.OrdinalIgnoreCase) == false && user.IsPlatformAdmin == false && user.NormalizedEmail != "demo@erp.local" && user.NormalizedEmail != "demo2@erp.local")
                user.DisplayName = displayName;
        }
        var membership = await db.TenantMemberships.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenant.Id && m.UserId == user.Id, ct);
        if (membership is null)
        {
            membership = new TenantMembership
            {
                TenantId = tenant.Id, UserId = user.Id, Status = "Active", EmployeeReference = employeeRef,
                JoinedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
            };
            db.TenantMemberships.Add(membership);
        }
        else
        {
            if (membership.Status != "Active") { membership.Status = "Active"; membership.UpdatedAtUtc = DateTime.UtcNow; }
            if (string.IsNullOrWhiteSpace(membership.EmployeeReference) && employeeRef is not null) membership.EmployeeReference = employeeRef;
        }
        var role = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == roleCode && r.TenantId == null, ct);
        if (role is not null && !await db.RoleAssignments.IgnoreQueryFilters().AnyAsync(a => a.TenantId == tenant.Id && a.MembershipId == membership.Id && a.RoleId == role.Id, ct))
        {
            db.RoleAssignments.Add(new RoleAssignment { TenantId = tenant.Id, MembershipId = membership.Id, RoleId = role.Id, DataScope = "AllTenant" });
        }
        // Ensure each demo user has a phone and a primary address record.
        if (!await db.Addresses.IgnoreQueryFilters().AnyAsync(a => a.TenantId == tenant.Id && a.OwnerType == "User" && a.OwnerId == user.Id, ct))
        {
            var country = await db.Countries.FirstOrDefaultAsync(c => c.Code == "BD", ct);
            var state = country is null ? null : await db.StateProvinces.FirstOrDefaultAsync(s => s.CountryId == country.Id && s.Name.Contains("ঢাকা"), ct);
            db.Addresses.Add(new Address
            {
                TenantId = tenant.Id, OwnerType = "User", OwnerId = user.Id, Label = "Primary", RecipientName = displayName,
                PhoneNumber = phone, Line1 = "House 12, Road 5, Dhanmondi", City = "Dhaka", CountryId = country?.Id, StateProvinceId = state?.Id,
                PostalCode = "1205", IsDefault = true
            });
        }
    }
}
