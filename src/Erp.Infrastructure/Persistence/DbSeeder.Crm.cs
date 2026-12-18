using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Modules.Crm;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

public static partial class DbSeeder
{
    private static readonly string[] CrmAllPermissions =
    [
        CrmPermissions.CustomersRead, CrmPermissions.CustomersManage, CrmPermissions.ProductsRead, CrmPermissions.ProductsManage,
        CrmPermissions.PriceListsRead, CrmPermissions.PriceListsManage, CrmPermissions.SalespeopleRead, CrmPermissions.SalespeopleManage,
        CrmPermissions.DealsRead, CrmPermissions.DealsCreate, CrmPermissions.DealsUpdate, CrmPermissions.DealsReassign,
        CrmPermissions.DealsMarkLost, CrmPermissions.DealsDiscard, CrmPermissions.QuotationsRead, CrmPermissions.QuotationsManage,
        CrmPermissions.QuotationsApprove, CrmPermissions.QuotationsPdf, CrmPermissions.DashboardDirector, CrmPermissions.AuditRead,
        CrmPermissions.SettingsManage, CrmPermissions.DemoDataManage
    ];

    private static readonly string[] CrmReferenceReads =
    [
        CrmPermissions.CustomersRead, CrmPermissions.ProductsRead, CrmPermissions.PriceListsRead, CrmPermissions.SalespeopleRead
    ];

    private static readonly string[] CrmAdminPermissions =
    [
        CrmPermissions.CustomersRead, CrmPermissions.CustomersManage, CrmPermissions.ProductsRead, CrmPermissions.ProductsManage,
        CrmPermissions.PriceListsRead, CrmPermissions.PriceListsManage, CrmPermissions.SalespeopleRead, CrmPermissions.SalespeopleManage,
        CrmPermissions.SettingsManage, CrmPermissions.DemoDataManage, CrmPermissions.AuditRead, Permissions.ImportsManage, Permissions.UsersRead
    ];

    private static readonly string[] CrmSalespersonPermissions =
    [
        CrmPermissions.CustomersRead, CrmPermissions.ProductsRead, CrmPermissions.PriceListsRead, CrmPermissions.SalespeopleRead,
        CrmPermissions.DealsRead, CrmPermissions.DealsCreate, CrmPermissions.DealsUpdate, CrmPermissions.DealsMarkLost,
        CrmPermissions.DealsDiscard, CrmPermissions.QuotationsRead, CrmPermissions.QuotationsManage, CrmPermissions.QuotationsPdf,
        CrmPermissions.AuditRead
    ];

    private static readonly string[] CrmSalesDirectorPermissions =
        CrmSalespersonPermissions.Concat([CrmPermissions.DealsReassign, CrmPermissions.QuotationsApprove, CrmPermissions.DashboardDirector]).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    private static readonly Dictionary<string, (string Bn, string En)> CrmErrorMessages = new()
    {
        [ErrorCodes.ResourceNotFound] = ("রিসোর্স পাওয়া যায়নি।", "Resource not found."),
        [ErrorCodes.LineQuantityInvalid] = ("পরিমাণ একটি পূর্ণসংখ্যা এবং কমপক্ষে ১ হতে হবে।", "Quantity must be a whole number of at least 1."),
        [ErrorCodes.QuotationNotEditable] = ("শুধুমাত্র খসড়া কোটেশন সম্পাদনা করা যায়।", "Only Draft quotations can be edited."),
        [ErrorCodes.QuotationNoLines] = ("পাঠানোর আগে অন্তত একটি লাইন যোগ করুন।", "A quotation must have at least one line before sending."),
        [ErrorCodes.ApprovalRequired] = ("পাঠানোর আগে পরিচালকের অনুমোদন প্রয়োজন।", "Director approval is required before sending."),
        [ErrorCodes.ApprovalPending] = ("অনুমোদন এখনও অপেক্ষমাণ আছে।", "Approval is still pending."),
        [ErrorCodes.ApprovalRejected] = ("অনুমোদন প্রত্যাখ্যাত হয়েছে।", "Approval was rejected."),
        [ErrorCodes.ApprovalStale] = ("অনুমোদন বাসি হয়েছে; কনটেন্ট পরিবর্তিত হয়েছে।", "Approval is stale; quotation content changed."),
        [ErrorCodes.ApproverIsCreator] = ("নির্মাতা নিজেই কোটেশন অনুমোদন করতে পারবেন না।", "The creator cannot approve their own quotation."),
        [ErrorCodes.PriceListItemUnavailable] = ("মূল্য তালিকায় সক্রিয় মূল্য পাওয়া যায়নি।", "No active price-list item is available for the product."),
        [ErrorCodes.QuotationExpired] = ("কোটেশনের মেয়াদ শেষ হয়েছে।", "The quotation has expired."),
        [ErrorCodes.QuotationNotAcceptable] = ("কোটেশন গ্রহণযোগ্য নয়।", "The quotation is not acceptable in its current state."),
        [ErrorCodes.DealAlreadyClosed] = ("ডিল ইতিমধ্যে জয়ী বা হারানো অবস্থায় আছে।", "The deal is already Won or Lost."),
        [ErrorCodes.EvidenceRequired] = ("গ্রহণের জন্য প্রমাণ প্রয়োজন।", "Acceptance evidence is required."),
        [ErrorCodes.LostReasonRequired] = ("হারানোর একটি বৈধ কারণ প্রয়োজন।", "A valid Lost reason is required."),
        [ErrorCodes.DealWonByAcceptanceOnly] = ("শুধুমাত্র কোটেশন গ্রহণের মাধ্যমে ডিল জয়ী হতে পারে।", "A deal can only become Won through quotation acceptance."),
        [ErrorCodes.IdempotencyKeyReused] = ("একই আইডেম্পোটেন্সি কী ভিন্ন অনুরোধে ব্যবহৃত হয়েছে।", "Idempotency key was reused with a different request."),
        [ErrorCodes.OwnerInactive] = ("নির্বাচিত বিক্রয়কর্মী নিষ্ক্রিয়।", "The selected salesperson is inactive."),
        [ErrorCodes.ReopenNotAllowed] = ("হারানো ডিল পুনরায় খোলা যাবে না।", "Reopening a Lost deal is not allowed in v1."),
        [ErrorCodes.OwnerRequired] = ("একজন সক্রিয় বিক্রয়কর্মী প্রয়োজন।", "An active salesperson profile is required.")
    };

    private static readonly Dictionary<string, (string Key, string Bn, string En)> CrmTextResources = new()
    {
        ["crm.notification.approvalRequested.title"] = ("crm.notification.approvalRequested.title", "অনুমোদনের অনুরোধ", "Approval requested"),
        ["crm.notification.approvalRequested.body"] = ("crm.notification.approvalRequested.body", "কোটেশন {{quote}} ({{amount}}) অনুমোদনের জন্য অপেক্ষমাণ।", "Quotation {{quote}} ({{amount}}) is awaiting approval."),
        ["crm.notification.approvalDecided.title"] = ("crm.notification.approvalDecided.title", "অনুমোদনের সিদ্ধান্ত", "Approval decision"),
        ["crm.notification.approvalDecided.body"] = ("crm.notification.approvalDecided.body", "কোটেশন {{quote}} সিদ্ধান্ত: {{decision}}। মন্তব্য: {{comment}}", "Quotation {{quote}} decision: {{decision}}. Comment: {{comment}}"),
        ["crm.notification.dealWon.title"] = ("crm.notification.dealWon.title", "ডিল জয়ী হয়েছে", "Deal won"),
        ["crm.notification.dealWon.body"] = ("crm.notification.dealWon.body", "ডিল {{deal}} জয়ী হয়েছে; কোটেশন {{quote}}, {{amount}}, গ্রাহক {{customer}}।", "Deal {{deal}} is Won via quotation {{quote}}, {{amount}}, customer {{customer}}."),
        ["crm.notification.expirySoon.title"] = ("crm.notification.expirySoon.title", "কোটেশনের মেয়াদ শেষ হচ্ছে", "Quotation expiring soon"),
        ["crm.notification.expirySoon.body"] = ("crm.notification.expirySoon.body", "কোটেশন {{quote}} {{validUntil}} তারিখে মেয়াদ শেষ হবে; পরিমাণ {{amount}}।", "Quotation {{quote}} expires at {{validUntil}}; amount {{amount}}."),
        ["crm.decision.approved"] = ("crm.decision.approved", "অনুমোদিত", "Approved"),
        ["crm.decision.rejected"] = ("crm.decision.rejected", "প্রত্যাখ্যাত", "Rejected")
    };

    public static async Task SeedCrmCatalogAsync(ErpDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        foreach (var code in CrmAllPermissions)
        {
            if (await db.Permissions.AnyAsync(p => p.Code == code, ct)) continue;
            var parts = code.Split('.');
            db.Permissions.Add(new Permission
            {
                Code = code,
                Module = parts[0],
                Resource = parts.Length > 1 ? parts[1] : parts[0],
                Action = parts.Length > 2 ? parts[2] : "access",
                DescriptionKey = "permission." + code
            });
        }
        await db.SaveChangesAsync(ct);

        async Task<Role> EnsureRoleAsync(string code, string name)
        {
            var role = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.TenantId == null && r.Code == code, ct);
            if (role is not null) return role;
            role = new Role { Code = code, Name = name, TenantId = null, IsSystem = true, Version = 1, CreatedAtUtc = now };
            db.Roles.Add(role);
            await db.SaveChangesAsync(ct);
            return role;
        }

        var salesperson = await EnsureRoleAsync(CrmConstants.RoleCodes.Salesperson, "CRM Salesperson");
        var director = await EnsureRoleAsync(CrmConstants.RoleCodes.SalesDirector, "CRM Sales Director");
        var admin = await EnsureRoleAsync(CrmConstants.RoleCodes.Admin, "CRM Administrator");
        var owner = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.TenantId == null && r.Code == "TenantOwner", ct);
        var tenantAdmin = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.TenantId == null && r.Code == "TenantAdministrator", ct);
        var demoAdmin = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.TenantId == null && r.Code == "DemoAdministrator", ct);

        async Task GiveAsync(Role? role, IEnumerable<string> codes)
        {
            if (role is null) return;
            var existingPermissionIds = (await db.RolePermissions.Where(rp => rp.RoleId == role.Id).Select(rp => rp.PermissionId).ToListAsync(ct)).ToHashSet();
            foreach (var code in codes.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var permission = await db.Permissions.FirstOrDefaultAsync(p => p.Code == code, ct);
                if (permission is not null && existingPermissionIds.Add(permission.Id))
                    db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
            }
        }

        await GiveAsync(salesperson, CrmSalespersonPermissions);
        await GiveAsync(director, CrmSalesDirectorPermissions);
        await GiveAsync(admin, CrmAdminPermissions);
        await GiveAsync(owner, CrmAdminPermissions);
        await GiveAsync(tenantAdmin, CrmAdminPermissions);
        await GiveAsync(demoAdmin, CrmAdminPermissions);
        await db.SaveChangesAsync(ct);

        if (!await db.ModuleRegistrations.IgnoreQueryFilters().AnyAsync(m => m.ModuleId == CrmConstants.ModuleId, ct))
        {
            var manifest = new ModuleManifest
            {
                ModuleId = CrmConstants.ModuleId,
                DisplayName = "CRM Quotations & Deal Management",
                Version = "1.0.0",
                CoreCompatibilityRange = ">=1.0.0 <2.0.0",
                Permissions = CrmAllPermissions.ToList(),
                NavigationKeys = ["crm.deals", "crm.quotations", "crm.approvals", "crm.dashboard", "crm.reference"],
                ConfigurationKeys = CrmConstants.SettingDefaults.Keys.ToList(),
                LocalizationLocales = ["bn-BD", "en"],
                LegalPolicyHooks = [],
                Jobs = ["crm.expiry-sweep", "crm.notifications"],
                Events = ["crm.deal.created", "crm.deal.won", "crm.quotation.sent", "crm.quotation.accepted", "crm.quotation.expired"],
                Migrations = ["crm-0001"],
                EntitlementFeatureKey = CrmConstants.Entitlement,
                DataOwnership = CrmConstants.ModuleId
            };
            db.ModuleRegistrations.Add(new ModuleRegistration
            {
                ModuleId = CrmConstants.ModuleId,
                DisplayName = manifest.DisplayName,
                Version = "1.0.0",
                CoreCompatibilityRange = manifest.CoreCompatibilityRange,
                ManifestJson = JsonSerializer.Serialize(manifest),
                IsEnabledByDefault = true,
                RegisteredAtUtc = now
            });
            await db.SaveChangesAsync(ct);
        }
        foreach (var code in new[] { "DEMO", "DEMO2" })
        {
            var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == code, ct);
            if (tenant is null) continue;
            if (!await db.FeatureEntitlements.IgnoreQueryFilters().AnyAsync(e => e.TenantId == tenant.Id && e.FeatureKey == CrmConstants.Entitlement, ct))
                db.FeatureEntitlements.Add(new FeatureEntitlement { TenantId = tenant.Id, FeatureKey = CrmConstants.Entitlement, IsEnabled = true, Source = "Plan" });
        }
        await db.SaveChangesAsync(ct);

        foreach (var (code, messages) in CrmErrorMessages)
        {
            await EnsureLocalizationAsync(db, "Core", "error." + code, messages.Bn, messages.En, now, ct);
        }
        foreach (var (key, text) in CrmTextResources)
            await EnsureLocalizationAsync(db, "CRM", text.Key, text.Bn, text.En, now, ct);

        await EnsureTemplateAsync(db, "CrmApprovalRequested",
            "{{tenant}} - অনুমোদনের অনুরোধ", "<p>কোটেশন {{quote}} ({{amount}}) অনুমোদনের জন্য অপেক্ষমাণ।</p>", "কোটেশন {{quote}} ({{amount}}) অনুমোদনের জন্য অপেক্ষমাণ।",
            "{{tenant}} - Approval requested", "<p>Quotation {{quote}} ({{amount}}) is awaiting approval.</p>", "Quotation {{quote}} ({{amount}}) is awaiting approval.", now, ct);
        await EnsureTemplateAsync(db, "CrmApprovalDecided",
            "{{tenant}} - অনুমোদনের সিদ্ধান্ত", "<p>কোটেশন {{quote}} সিদ্ধান্ত: {{decision}}। মন্তব্য: {{comment}}</p>", "কোটেশন {{quote}} সিদ্ধান্ত: {{decision}}। মন্তব্য: {{comment}}",
            "{{tenant}} - Approval decision", "<p>Quotation {{quote}} decision: {{decision}}. Comment: {{comment}}</p>", "Quotation {{quote}} decision: {{decision}}. Comment: {{comment}}", now, ct);
        await EnsureTemplateAsync(db, "CrmDealWon",
            "{{tenant}} - ডিল জয়ী হয়েছে", "<p>ডিল {{deal}} জয়ী হয়েছে; কোটেশন {{quote}}, {{amount}}, গ্রাহক {{customer}}।</p>", "ডিল {{deal}} জয়ী হয়েছে; কোটেশন {{quote}}, {{amount}}, গ্রাহক {{customer}}।",
            "{{tenant}} - Deal won", "<p>Deal {{deal}} is Won via quotation {{quote}}, {{amount}}, customer {{customer}}.</p>", "Deal {{deal}} is Won via quotation {{quote}}, {{amount}}, customer {{customer}}.", now, ct);
        await EnsureTemplateAsync(db, "CrmExpirySoon",
            "{{tenant}} - কোটেশনের মেয়াদ শেষ হচ্ছে", "<p>কোটেশন {{quote}} {{validUntil}} তারিখে মেয়াদ শেষ হবে; পরিমাণ {{amount}}।</p>", "কোটেশন {{quote}} {{validUntil}} তারিখে মেয়াদ শেষ হবে; পরিমাণ {{amount}}।",
            "{{tenant}} - Quotation expiring soon", "<p>Quotation {{quote}} expires at {{validUntil}}; amount {{amount}}.</p>", "Quotation {{quote}} expires at {{validUntil}}; amount {{amount}}.", now, ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureLocalizationAsync(ErpDbContext db, string module, string key, string bn, string en, DateTime now, CancellationToken ct)
    {
        foreach (var (locale, text) in new[] { ("bn-BD", bn), ("en", en) })
        {
            if (await db.LocalizationResources.IgnoreQueryFilters().AnyAsync(r => r.TenantId == null && r.Module == module && r.ResourceKey == key && r.Locale == locale && r.Version == 1, ct)) continue;
            db.LocalizationResources.Add(new LocalizationResource
            {
                TenantId = null,
                Module = module,
                ResourceKey = key,
                Locale = locale,
                Version = 1,
                Text = text,
                Status = "Published",
                PublishedAtUtc = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }
    }

    private static async Task EnsureTemplateAsync(ErpDbContext db, string key, string subjectBn, string htmlBn, string textBn,
        string subjectEn, string htmlEn, string textEn, DateTime now, CancellationToken ct)
    {
        foreach (var (locale, subject, html, text) in new[] { ("bn-BD", subjectBn, htmlBn, textBn), ("en", subjectEn, htmlEn, textEn) })
        {
            if (await db.NotificationTemplates.IgnoreQueryFilters().AnyAsync(t => t.TenantId == null && t.Module == "CRM" && t.TemplateKey == key && t.Locale == locale && t.Version == 1, ct)) continue;
            db.NotificationTemplates.Add(new NotificationTemplate
            {
                TenantId = null,
                Module = "CRM",
                TemplateKey = key,
                Locale = locale,
                Version = 1,
                SubjectTemplate = subject,
                HtmlTemplate = html,
                TextTemplate = text,
                PlaceholdersJson = "[]",
                Status = "Published",
                PublishedAtUtc = now,
                CreatedAtUtc = now
            });
        }
    }
}
