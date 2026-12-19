using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Api;

public static class EndpointsPlatformAdmin
{
    private static object SafeUserWithPhone(User user) => new
    {
        user.Id,
        user.Email,
        user.EmployeeId,
        user.PhoneNumber,
        user.DisplayName,
        user.PreferredLanguage,
        user.Status,
        user.MfaEnabled,
        user.IsPlatformAdmin
    };

    public static void MapPlatformAdmin(this WebApplication app)
    {
        // Geography and languages lookup
        app.MapGet("/api/app/countries", async (HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok((await admin.ListCountriesAsync(ct)).Select(c => new { c.Id, c.Code, c.Name, c.NameBn, c.ThreeLetterCode, c.NumericCode }));
        });
        app.MapGet("/api/app/countries/{id:guid}/states", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok((await admin.ListStatesAsync(id, ct)).Select(s => new { s.Id, s.CountryId, s.Name, s.NameEn, s.NameBn, s.Abbreviation }));
        });
        app.MapGet("/api/app/languages", async (HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok((await admin.ListLanguagesAsync(ct)).Select(l => new { l.Id, l.Code, l.Name, l.NativeName, l.IsActive, l.IsRtl }));
        });

        // Platform admin: MFA login codes (minimum one active)
        app.MapGet("/api/app/platform/mfa-codes", async (HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            return Results.Ok(await admin.ListMfaCodesAsync(ct));
        });
        app.MapPost("/api/app/platform/mfa-codes", async (MfaCodeRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            return Results.Ok(await admin.AddMfaCodeAsync(req.Code, req.Label ?? "Platform admin code", tc.UserId, ct));
        });
        app.MapDelete("/api/app/platform/mfa-codes/{id:guid}", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            await admin.RemoveMfaCodeAsync(id, tc.UserId, ct);
            return Results.Ok(new { removed = true });
        });

        // Platform admin: user administration across tenants
        app.MapPut("/api/app/platform/users/{id:guid}", async (Guid id, AdminUserUpdateRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var user = await admin.AdminUpdateUserAsync(req.TenantId, id, req.DisplayName, req.Email, req.PhoneNumber, req.EmployeeId, req.PreferredLanguage, req.Status, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });
        app.MapPost("/api/app/platform/users/{id:guid}/reset-password", async (Guid id, AdminResetPasswordRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var user = await admin.AdminResetPasswordAsync(req.TenantId, id, req.NewPassword, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });
        app.MapPost("/api/app/platform/users/{id:guid}/mfa", async (Guid id, AdminMfaToggleRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var user = await admin.AdminSetMfaAsync(req.TenantId, id, req.Enabled, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });

        // Self-service profile and password
        app.MapPut("/api/app/users/me/profile", async (OwnProfileUpdateRequest req, HttpContext ctx, AccountService accounts, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var user = await accounts.UpdateOwnProfileAsync(tc.UserId!.Value, req.DisplayName, req.PhoneNumber, req.PreferredLanguage, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });
        app.MapPost("/api/app/users/me/change-password", async (ChangeOwnPasswordRequest req, HttpContext ctx, AccountService accounts, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await accounts.ChangeOwnPasswordAsync(tc.UserId!.Value, req.CurrentPassword, req.NewPassword, ct);
            return Results.Ok(new { changed = true });
        });

        // Tenant admin: user administration within tenant
        app.MapPut("/api/app/users/{id:guid}", async (Guid id, AdminUserUpdateRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            var user = await admin.AdminUpdateUserAsync(ctx.RequireTenant(), id, req.DisplayName, req.Email, req.PhoneNumber, req.EmployeeId, req.PreferredLanguage, null, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });
        app.MapPost("/api/app/users/{id:guid}/reset-password", async (Guid id, AdminResetPasswordRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            var user = await admin.AdminResetPasswordAsync(ctx.RequireTenant(), id, req.NewPassword, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });
        app.MapPost("/api/app/users/{id:guid}/mfa", async (Guid id, AdminMfaToggleRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            var user = await admin.AdminSetMfaAsync(ctx.RequireTenant(), id, req.Enabled, tc.UserId, ct);
            return Results.Ok(SafeUserWithPhone(user));
        });

        // Addresses
        app.MapPost("/api/app/platform/addresses", async (AddressRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var address = await admin.SaveAddressAsync(req.TenantId, req.OwnerId, req.OwnerType, req.Id, req.Label ?? "Primary", req.RecipientName, req.PhoneNumber, req.Line1, req.Line2, req.City, req.CountryId, req.StateProvinceId, req.PostalCode, req.IsDefault, tc.UserId, ct);
            return Results.Ok(address);
        });
        app.MapDelete("/api/app/platform/addresses/{id:guid}", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            await admin.DeleteAddressAnyAsync(id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        app.MapGet("/api/app/addresses", async (HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersRead);
            var tenantId = ctx.RequireTenant();
            var addresses = await admin.ListTenantAddressesAsync(tenantId, ct);
            return Results.Ok(addresses.Select(a => new { a.Id, a.TenantId, a.OwnerType, a.OwnerId, a.Label, a.RecipientName, a.PhoneNumber, a.Line1, a.Line2, a.City, a.CountryId, a.StateProvinceId, a.PostalCode, a.IsDefault }));
        });
        app.MapPost("/api/app/addresses", async (AddressRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = ctx.RequireTenant();
            var ownerType = string.IsNullOrWhiteSpace(req.OwnerType) ? "User" : req.OwnerType.Trim();
            if (ownerType.Equals("User", StringComparison.OrdinalIgnoreCase))
            {
                if (req.OwnerId.HasValue && req.OwnerId != tc.UserId)
                    await ctx.RequirePermissionAsync(Permissions.UsersManage);
            }
            else
            {
                await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            }
            var address = await admin.SaveAddressAsync(tenantId, req.OwnerId, ownerType, req.Id, req.Label ?? "Primary", req.RecipientName, req.PhoneNumber, req.Line1, req.Line2, req.City, req.CountryId, req.StateProvinceId, req.PostalCode, req.IsDefault, tc.UserId, ct);
            return Results.Ok(address);
        });
        app.MapDelete("/api/app/addresses/{id:guid}", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = ctx.RequireTenant();
            var address = await admin.GetAddressAsync(tenantId, id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Address not found.");
            if (address.OwnerType.Equals("User", StringComparison.OrdinalIgnoreCase))
            {
                if (address.OwnerId != tc.UserId)
                    await ctx.RequirePermissionAsync(Permissions.UsersManage);
            }
            else
            {
                await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            }
            await admin.DeleteAddressAsync(tenantId, id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });

        // Event logs
        app.MapGet("/api/app/platform/event-logs", async (HttpContext ctx, PlatformAdministrationService admin, int limit = 500, int page = 1, int pageSize = 20, string? severity = null, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePlatformAdminAsync();
            if (PagingQuery.WantsPaging(ctx))
            {
                var paged = await admin.ListEventLogsPagedAsync(true, page, pageSize, severity, fromUtc, toUtc, ct);
                return Results.Ok(new { items = paged.Items.Select(l => new { l.Id, l.TenantId, l.Severity, l.Source, l.EventType, l.Message, l.DetailsJson, l.CorrelationId, l.UserId, l.IpAddress, l.OccurredAtUtc, isGlobal = l.TenantId == null }), page = paged.Page, pageSize = paged.PageSize, totalCount = paged.TotalCount, totalPages = paged.TotalPages });
            }
            var logs = await admin.ListEventLogsAsync(true, limit, ct);
            return Results.Ok(logs.Select(l => new { l.Id, l.TenantId, l.Severity, l.Source, l.EventType, l.Message, l.DetailsJson, l.CorrelationId, l.UserId, l.IpAddress, l.OccurredAtUtc, isGlobal = l.TenantId == null }));
        });
        app.MapGet("/api/app/platform/event-logs/{id:guid}", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var log = await admin.GetEventLogAsync(id, true, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Event log not found.");
            return Results.Ok(new { log.Id, log.TenantId, log.Severity, log.Source, log.EventType, log.Message, log.DetailsJson, log.CorrelationId, log.UserId, log.IpAddress, log.OccurredAtUtc, isGlobal = log.TenantId == null });
        });
        app.MapGet("/api/app/event-logs/{id:guid}", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuditRead);
            ctx.RequireTenant();
            var log = await admin.GetEventLogAsync(id, false, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Event log not found.");
            return Results.Ok(new { log.Id, log.TenantId, log.Severity, log.Source, log.EventType, log.Message, log.DetailsJson, log.CorrelationId, log.UserId, log.IpAddress, log.OccurredAtUtc, isGlobal = false });
        });
        app.MapGet("/api/app/event-logs", async (HttpContext ctx, PlatformAdministrationService admin, int limit = 500, int page = 1, int pageSize = 20, string? severity = null, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuditRead);
            var tenantId = ctx.RequireTenant();
            if (PagingQuery.WantsPaging(ctx))
            {
                var paged = await admin.ListEventLogsPagedAsync(false, page, pageSize, severity, fromUtc, toUtc, ct);
                return Results.Ok(new { items = paged.Items.Select(l => new { l.Id, l.TenantId, l.Severity, l.Source, l.EventType, l.Message, l.DetailsJson, l.CorrelationId, l.UserId, l.IpAddress, l.OccurredAtUtc, isGlobal = false }), page = paged.Page, pageSize = paged.PageSize, totalCount = paged.TotalCount, totalPages = paged.TotalPages });
            }
            var logs = await admin.ListEventLogsAsync(false, limit, ct);
            return Results.Ok(logs.Select(l => new { l.Id, l.TenantId, l.Severity, l.Source, l.EventType, l.Message, l.DetailsJson, l.CorrelationId, l.UserId, l.IpAddress, l.OccurredAtUtc, isGlobal = false }));
        });
        app.MapPost("/api/app/platform/event-logs", async (EventLogRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            return Results.Ok(await admin.WriteEventLogAsync(req.TenantId, req.Severity, req.Source, req.EventType, req.Message, req.Details, tc.CorrelationId, tc.UserId, ct));
        });

        // Localization admin: platform + tenant matrix, cell save, language packs
        app.MapGet("/api/app/platform/localization/matrix", async (HttpContext ctx, LocalizationAdminService admin, Guid? tenantId, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            return Results.Ok(await admin.GetMatrixAsync(tenantId, ct));
        });
        app.MapPut("/api/app/platform/localization/resources", async (LocalizationCellRequest req, HttpContext ctx, LocalizationAdminService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            return Results.Ok(await admin.SaveCellAsync(req.TenantId, req.Module ?? "Core", req.Key, req.Locale, req.Text, tc.UserId, ct));
        });
        app.MapPost("/api/app/platform/localization/languages", async (LanguagePackRequest req, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var pack = await admin.AddLanguageAsync(req.Code, req.Name, req.NativeName, req.IsRtl, tc.UserId, ct);
            return Results.Ok(new { pack.Id, pack.Code, pack.Name, pack.NativeName, pack.IsActive, pack.IsRtl });
        });
        app.MapGet("/api/app/localization/admin/matrix", async (HttpContext ctx, LocalizationAdminService admin, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            return Results.Ok(await admin.GetMatrixAsync(ctx.RequireTenant(), ct));
        });
        app.MapPut("/api/app/localization/admin/resources", async (LocalizationCellRequest req, HttpContext ctx, LocalizationAdminService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            return Results.Ok(await admin.SaveCellAsync(ctx.RequireTenant(), req.Module ?? "Core", req.Key, req.Locale, req.Text, tc.UserId, ct));
        });

        // Tenant details, domain delete, addresses listing
        app.MapGet("/api/app/platform/tenants/{id:guid}/detail", async (Guid id, HttpContext ctx, TenantService tenants, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var tenant = await admin.GetTenantDetailAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
            var usage = await tenants.GetUsageAsync(id, ct);
            var domains = await tenants.ListDomainsAsync(id, ct);
            var addresses = await admin.ListTenantAddressesAsync(id, ct);
            var users = await tenants.CountUsersAsync(id, ct);
            return Results.Ok(new
            {
                tenant = new { tenant.Id, tenant.Code, tenant.Name, tenant.LegalName, tenant.Status, tenant.Country, tenant.Currency, tenant.TimeZone, tenant.DefaultLanguage, tenant.SupportedLanguages, tenant.PlanCode, tenant.MaxUsers, tenant.RegistrationDetails, tenant.ProvisioningHistoryJson, tenant.CreatedAtUtc, tenant.UpdatedAtUtc, userCount = users },
                usage,
                domains = domains.Select(d => new { d.Id, d.TenantId, d.Domain, d.CreatedAtUtc }),
                addresses = addresses.Select(a => new { a.Id, a.TenantId, a.OwnerType, a.OwnerId, a.Label, a.RecipientName, a.PhoneNumber, a.Line1, a.Line2, a.City, a.CountryId, a.StateProvinceId, a.PostalCode, a.IsDefault })
            });
        });
        app.MapDelete("/api/app/platform/tenants/{id:guid}/domains/{domainId:guid}", async (Guid id, Guid domainId, HttpContext ctx, PlatformAdministrationService admin, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            await admin.DeleteDomainAsync(id, domainId, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        app.MapGet("/api/app/platform/tenants/{id:guid}/addresses", async (Guid id, HttpContext ctx, PlatformAdministrationService admin, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok(await admin.ListTenantAddressesAsync(id, ct));
        });

        // Employee self-service workspace (available to any authenticated tenant member without admin permissions)
        app.MapGet("/api/app/me/workspace", async (HttpContext ctx, AuthorizationService authz, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            if (!tc.TenantId.HasValue || !tc.UserId.HasValue)
                return Results.Ok(new { userId = tc.UserId, permissions = Array.Empty<string>() });
            var permissions = await authz.GetEffectivePermissionsAsync(tc.TenantId.Value, tc.UserId.Value, tc.MembershipId, ct);
            return Results.Ok(new { userId = tc.UserId, permissions });
        });
        app.MapGet("/api/app/me/profile", async (HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = ctx.RequireTenant();
            return Results.Ok(await svc.GetUserProfileAsync(tenantId, tc.UserId!.Value, ct));
        });
        app.MapPost("/api/app/me/leave-requests", async (LeaveRequestInput req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.AddLeaveRequestAsync(ctx.RequireTenant(), tc.UserId!.Value, req.LeaveTypeId, req.StartDate, req.EndDate, req.Reason, tc.UserId, ct));
        });
        app.MapGet("/api/app/me/leave-approvals", async (HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetManagerLeaveApprovalsAsync(ctx.RequireTenant(), tc.UserId!.Value, ct));
        });
        app.MapPost("/api/app/me/leave-approvals/{id:guid}/approve", async (Guid id, LeaveDecisionRequest? req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ReviewLeaveRequestAsync(ctx.RequireTenant(), tc.UserId!.Value, id, true, req?.Comment, ct));
        });
        app.MapPost("/api/app/me/leave-approvals/{id:guid}/reject", async (Guid id, LeaveDecisionRequest? req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ReviewLeaveRequestAsync(ctx.RequireTenant(), tc.UserId!.Value, id, false, req?.Comment, ct));
        });

        // Tenant user 360-degree profile: roles, organization, manager, career, attendance, leave, approval rules
        app.MapGet("/api/app/users/{id:guid}/profile", async (Guid id, HttpContext ctx, EmployeeProfileService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersRead);
            return Results.Ok(await svc.GetUserProfileAsync(ctx.RequireTenant(), id, ct));
        });
        app.MapPost("/api/app/users/{id:guid}/career-events", async (Guid id, CareerEventRequest req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            return Results.Ok(await svc.AddCareerEventAsync(ctx.RequireTenant(), id, req.EventType, req.Title, req.EffectiveDate, req.PreviousPosition, req.NewPosition, req.Score, req.Details ?? "{}", tc.UserId, ct));
        });
        app.MapPost("/api/app/users/{id:guid}/attendance", async (Guid id, AttendanceRequest req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            return Results.Ok(await svc.AddAttendanceAsync(ctx.RequireTenant(), id, req.WorkDate, req.Status, req.WorkHours, req.Notes, tc.UserId, ct));
        });
        app.MapPost("/api/app/users/{id:guid}/leave-requests", async (Guid id, LeaveRequestInput req, HttpContext ctx, EmployeeProfileService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            return Results.Ok(await svc.AddLeaveRequestAsync(ctx.RequireTenant(), id, req.LeaveTypeId, req.StartDate, req.EndDate, req.Reason, tc.UserId, ct));
        });
    }
}
