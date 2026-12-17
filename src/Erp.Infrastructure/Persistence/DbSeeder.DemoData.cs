using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Persistence;

public static partial class DbSeeder
{
    private static readonly string[] DemoModuleIds =
    [
        "core.tenant", "core.identity", "core.organization", "core.authorization", "core.configuration",
        "core.communication", "core.audit", "core.workflow", "core.documents", "core.api",
        "core.localization", "core.legal", "core.caching", "core.bulk", "core.modules"
    ];

    /// <summary>
    /// Deterministic, idempotent demo data for the clean ABP database. Runs on
    /// every startup/seed so an existing fresh demo database is completed
    /// without ever importing legacy rows or duplicating records.
    /// </summary>
    public static async Task SeedDemoDataAsync(ErpDbContext db, IPasswordHasher hasher, IConfiguration config, CancellationToken ct = default)
    {
        if (!config.GetValue("Seed:DemoTenant", false)) return;
        var demoPass = config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(demoPass)) return;

        var demo = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO", ct);
        if (demo is null) return;

        var demoEmail = config["Seed:DemoEmail"] ?? "demo@erp.local";
        var demoUser = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == demoEmail.ToUpperInvariant(), ct);
        var demoRole = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == "DemoAdministrator", ct);

        // Enrich the primary demo tenant with organization, workflow, numbering and integration samples.
        var dhk = await db.OrganizationUnits.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.TenantId == demo.Id && u.Code == "DHK", ct);
        var hr = await db.OrganizationUnits.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.TenantId == demo.Id && u.Code == "HR", ct);
        if (dhk is null)
        {
            dhk = new OrganizationUnit { TenantId = demo.Id, Type = "Branch", Code = "DHK", Name = "Dhaka Head Office" };
            db.OrganizationUnits.Add(dhk);
        }
        if (hr is null)
        {
            hr = new OrganizationUnit { TenantId = demo.Id, Type = "Department", Code = "HR", Name = "Human Resources" };
            db.OrganizationUnits.Add(hr);
        }

        var fin = await EnsureOrgUnitAsync(db, demo.Id, "FIN", "Department", "Finance & Accounts", dhk.Id, ct);
        var it = await EnsureOrgUnitAsync(db, demo.Id, "IT", "Department", "Information Technology", dhk.Id, ct);

        var hrManager = await EnsurePositionAsync(db, demo.Id, "HR-MGR", "HR Manager", "G-5", hr.Id, ct);
        var finExec = await EnsurePositionAsync(db, demo.Id, "FIN-EXEC", "Finance Executive", "G-3", fin.Id, ct);
        var softwareEngineer = await EnsurePositionAsync(db, demo.Id, "IT-ENG", "Software Engineer", "G-4", it.Id, ct);

        await EnsureEmployeeAssignmentAsync(db, demo.Id, "DEMO-EMP-001", "Ayesha Rahman", hr.Id, hrManager.Id, "2026-01-01", ct);
        await EnsureEmployeeAssignmentAsync(db, demo.Id, "DEMO-EMP-002", "Rahim Uddin", fin.Id, finExec.Id, "2026-01-01", ct);
        await EnsureEmployeeAssignmentAsync(db, demo.Id, "DEMO-EMP-003", "Nusrat Jahan", it.Id, softwareEngineer.Id, "2026-02-01", ct);
        await EnsureReportingAsync(db, demo.Id, "DEMO-EMP-001", "DEMO-MGR-001", "Primary", "2026-01-01", ct);
        await EnsureReportingAsync(db, demo.Id, "DEMO-EMP-002", "DEMO-MGR-001", "Primary", "2026-01-01", ct);

        if (demoUser is not null && demoRole is not null)
        {
            var demoMembership = await db.TenantMemberships.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == demo.Id && m.UserId == demoUser.Id, ct);
            if (demoMembership is not null && !await db.RoleAssignments.IgnoreQueryFilters().AnyAsync(a => a.TenantId == demo.Id && a.MembershipId == demoMembership.Id && a.RoleId == demoRole.Id, ct))
            {
                db.RoleAssignments.Add(new RoleAssignment { TenantId = demo.Id, MembershipId = demoMembership.Id, RoleId = demoRole.Id, DataScope = "AllTenant" });
            }
        }

        if (!await db.ConfigurationValues.IgnoreQueryFilters().AnyAsync(v => v.TenantId == demo.Id && v.Key == "Pagination:DefaultPageSize" && v.Scope == "Tenant", ct))
        {
            db.ConfigurationValues.Add(new ConfigurationValue
            {
                TenantId = demo.Id,
                Key = "Pagination:DefaultPageSize",
                Scope = "Tenant",
                ScopeReference = demo.Id.ToString(),
                Value = "20",
                EffectiveFromUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Version = 1
            });
        }

        if (!await db.WorkflowDefinitions.IgnoreQueryFilters().AnyAsync(w => w.TenantId == demo.Id && w.Code == "DEMO-DOC-APPROVAL" && w.Version == 1, ct))
        {
            db.WorkflowDefinitions.Add(new WorkflowDefinition
            {
                TenantId = demo.Id,
                Code = "DEMO-DOC-APPROVAL",
                Version = 1,
                Name = "Demo Document Approval",
                StepsJson = "[{\"step\":1,\"role\":\"TenantOwner\"},{\"step\":2,\"role\":\"TenantAdministrator\"}]",
                ConditionsJson = "{\"amountThreshold\":100000}",
                Status = "Published"
            });
        }

        if (!await db.NumberSequences.IgnoreQueryFilters().AnyAsync(n => n.TenantId == demo.Id && n.Module == "Core" && n.DocumentType == "DEMO-DOC" && n.BranchReference == "DHK" && n.FinancialYear == "2026", ct))
        {
            db.NumberSequences.Add(new NumberSequence
            {
                TenantId = demo.Id,
                Module = "Core",
                DocumentType = "DEMO-DOC",
                BranchReference = "DHK",
                FinancialYear = "2026",
                Prefix = "DEMO",
                Padding = 4,
                GapPolicy = "AllowGaps",
                ResetPolicy = "Never",
                StatutoryHookKey = "BD-STAT-001"
            });
        }

        if (!await db.WebhookSubscriptions.IgnoreQueryFilters().AnyAsync(w => w.TenantId == demo.Id && w.TargetUrl == "https://example.invalid/webhooks/erp-demo", ct))
        {
            db.WebhookSubscriptions.Add(new WebhookSubscription
            {
                TenantId = demo.Id,
                EventTypesCsv = "document.upload,workflow.approved",
                TargetUrl = "https://example.invalid/webhooks/erp-demo",
                IsActive = false
            });
        }

        if (!await db.ScheduledJobs.IgnoreQueryFilters().AnyAsync(j => j.TenantId == demo.Id && j.Name == "Demo Daily Reminder", ct))
        {
            db.ScheduledJobs.Add(new ScheduledJob
            {
                TenantId = demo.Id,
                Name = "Demo Daily Reminder",
                JobType = "DemoReminder",
                ScheduleCron = "0 9 * * *",
                NextRunAtUtc = new DateTime(2026, 12, 18, 3, 0, 0, DateTimeKind.Utc),
                TimeZone = DomainConstants.DefaultTimeZone,
                IsRecurring = true,
                IsEnabled = false,
                Status = "Paused"
            });
        }

        // Second representative demo tenant to exercise host/tenant isolation and provisioning.
        var demo2 = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "DEMO2", ct);
        if (demo2 is null)
        {
            demo2 = new Tenant
            {
                Code = "DEMO2",
                Name = "Demo Manufacturing Ltd.",
                LegalName = "Demo Manufacturing Limited",
                Status = "Active",
                PlanCode = "Enterprise",
                MaxUsers = 500,
                Country = "BD",
                Currency = "BDT",
                TimeZone = "Asia/Dhaka",
                DefaultLanguage = "bn-BD",
                SupportedLanguages = "bn-BD,en",
                ProvisioningHistoryJson = "[{\"status\":\"Active\",\"action\":\"demo-seed\"}]"
            };
            db.Tenants.Add(demo2);
            db.TenantSubscriptions.Add(new TenantSubscription { TenantId = demo2.Id, PlanCode = "Enterprise", MaxUsers = 500, FeaturesJson = "[]", Status = "Active", EffectiveFromUtc = DateTime.UtcNow });
            db.TenantDomains.Add(new TenantDomain { TenantId = demo2.Id, Domain = "demo2.erp.local" });
            db.OrganizationUnits.Add(new OrganizationUnit { TenantId = demo2.Id, Type = "Branch", Code = "CTG", Name = "Chattogram Factory" });
            db.EmailProviderConfigurations.Add(new EmailProviderConfiguration
            {
                TenantId = demo2.Id,
                Host = "capture.local",
                Port = 587,
                UseTls = true,
                Username = "demo2",
                FromAddress = "no-reply@demo2.local",
                FromName = "Demo Manufacturing",
                ReplyTo = "no-reply@demo2.local",
                IsActive = true,
                IsDefault = true
            });
            db.FeatureEntitlements.AddRange(DemoModuleIds.Select(id => new FeatureEntitlement { TenantId = demo2.Id, FeatureKey = "module:" + id, IsEnabled = true, Source = "Plan" }));
        }

        var demo2Email = "demo2@erp.local";
        var demo2User = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == demo2Email.ToUpperInvariant(), ct);
        if (demo2User is null)
        {
            demo2User = new User
            {
                Email = demo2Email,
                NormalizedEmail = demo2Email.ToUpperInvariant(),
                DisplayName = "Demo2 Administrator",
                PasswordHash = hasher.Hash(demoPass),
                PreferredLanguage = "en",
                Status = "Active"
            };
            db.Users.Add(demo2User);
        }
        if (!await db.TenantMemberships.IgnoreQueryFilters().AnyAsync(m => m.TenantId == demo2.Id && m.UserId == demo2User.Id, ct))
        {
            var membership = new TenantMembership { TenantId = demo2.Id, UserId = demo2User.Id, Status = "Active", JoinedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
            db.TenantMemberships.Add(membership);
            var role = await db.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == "TenantOwner", ct);
            if (role is not null)
            {
                db.RoleAssignments.Add(new RoleAssignment { TenantId = demo2.Id, MembershipId = membership.Id, RoleId = role.Id, DataScope = "AllTenant" });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task<OrganizationUnit> EnsureOrgUnitAsync(ErpDbContext db, Guid tenantId, string code, string type, string name, Guid? parentId, CancellationToken ct)
    {
        var existing = await db.OrganizationUnits.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Code == code, ct);
        if (existing is not null) return existing;
        var created = new OrganizationUnit { TenantId = tenantId, Type = type, Code = code, Name = name, ParentId = parentId };
        db.OrganizationUnits.Add(created);
        return created;
    }

    private static async Task<Position> EnsurePositionAsync(ErpDbContext db, Guid tenantId, string code, string title, string grade, Guid unitId, CancellationToken ct)
    {
        var existing = await db.Positions.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Code == code, ct);
        if (existing is not null) return existing;
        var created = new Position { TenantId = tenantId, Code = code, Title = title, Grade = grade, OrganizationUnitId = unitId };
        db.Positions.Add(created);
        return created;
    }

    private static async Task EnsureEmployeeAssignmentAsync(ErpDbContext db, Guid tenantId, string reference, string name, Guid unitId, Guid positionId, string effectiveFrom, CancellationToken ct)
    {
        if (await db.EmployeeOrganizationAssignments.IgnoreQueryFilters().AnyAsync(a => a.TenantId == tenantId && a.EmployeeReference == reference && a.OrganizationUnitId == unitId && a.PositionId == positionId, ct)) return;
        db.EmployeeOrganizationAssignments.Add(new EmployeeOrganizationAssignment
        {
            TenantId = tenantId,
            EmployeeReference = reference,
            EmployeeName = name,
            OrganizationUnitId = unitId,
            PositionId = positionId,
            EffectiveFrom = DateOnly.Parse(effectiveFrom),
            Reason = "Fresh demo seed"
        });
    }

    private static async Task EnsureReportingAsync(ErpDbContext db, Guid tenantId, string employeeReference, string managerReference, string relationshipType, string effectiveFrom, CancellationToken ct)
    {
        if (await db.ReportingRelationships.IgnoreQueryFilters().AnyAsync(r => r.TenantId == tenantId && r.EmployeeReference == employeeReference && r.ManagerEmployeeReference == managerReference && r.RelationshipType == relationshipType, ct)) return;
        db.ReportingRelationships.Add(new ReportingRelationship
        {
            TenantId = tenantId,
            EmployeeReference = employeeReference,
            ManagerEmployeeReference = managerReference,
            RelationshipType = relationshipType,
            EffectiveFrom = DateOnly.Parse(effectiveFrom)
        });
    }
}
