using System.IdentityModel.Tokens.Jwt;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api;

public static class EndpointsCore
{
    private static object SafeUser(User user) => new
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

    private static object SafeTenant(Tenant t, int userCount = 0) => new
    {
        t.Id,
        t.Code,
        t.Name,
        t.LegalName,
        t.Status,
        t.Country,
        t.Currency,
        t.TimeZone,
        t.DefaultLanguage,
        t.SupportedLanguages,
        t.PlanCode,
        t.MaxUsers,
        t.CreatedAtUtc,
        userCount
    };

    private static object SafePlan(Plan p) => new
    {
        p.Id,
        p.Code,
        p.Name,
        p.MaxUsers,
        p.FeaturesJson,
        p.IsActive,
        p.CreatedAtUtc
    };

    public static void MapCore(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "ERP_net_23" }));
        app.MapGet("/health/ready", async (IDatabaseHealthService dbHealth, IEmailDispatcher dispatcher, CancellationToken ct) =>
        {
            var dbOk = await dbHealth.CanConnectAsync(ct);
            var state = dispatcher.GetState();
            var interval = state.IntervalSeconds > 0 ? state.IntervalSeconds : 60;
            var heartbeatFresh = !state.LastHeartbeatUtc.HasValue || (DateTime.UtcNow - state.LastHeartbeatUtc.Value).TotalSeconds <= Math.Max(30, interval * 3.0);
            var ready = dbOk && heartbeatFresh && state.LastError is null;
            return Results.Json(new
            {
                status = ready ? "ready" : "not-ready",
                database = dbOk,
                dispatcher = new { state.IsRunning, state.LastRunAtUtc, state.LastHeartbeatUtc, state.QueueDepth, state.OldestPendingAgeSeconds, state.DeadLetterCount, state.IntervalSeconds, heartbeatFresh, lastError = state.LastError }
            }, statusCode: ready ? 200 : 503);
        });
        app.MapGet("/metrics", (IEmailDispatcher dispatcher, IEmailQueueMetrics queueMetrics, ICacheService cache, ApiMetrics apiMetrics) =>
        {
            var state = dispatcher.GetState();
            return Results.Ok(new
            {
                queue = new { state.QueueDepth, state.OldestPendingAgeSeconds, state.DeadLetterCount, state.TotalSent, state.TotalFailed, state.IntervalSeconds, state.LastHeartbeatUtc, lastError = state.LastError, counters = queueMetrics.Snapshot() },
                cache = cache.GetMetrics(),
                api = apiMetrics.Snapshot()
            });
        });

        var tenants = app.MapGroup("/api/app");
        tenants.MapPost("/tenants", async (RegisterTenantRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var tenant = await svc.RegisterAsync(req.Code, req.Name, req.LegalName ?? req.Name, req.RegistrationDetails, req.Domain, tc.UserId, ct);
            return Results.Created($"/api/app/tenants/{tenant.Id}", tenant);
        });
        tenants.MapGet("/platform/tenants", async (HttpContext ctx, TenantService svc, int page = 1, int pageSize = 20, string? search = null, string? status = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            if (PagingQuery.WantsPaging(ctx))
            {
                var paged = await svc.ListPagedAsync(page, pageSize, search, status, ct);
                var items = new List<object>();
                foreach (var tenant in paged.Items) items.Add(SafeTenant(tenant, await svc.CountUsersAsync(tenant.Id, ct)));
                return Results.Ok(new PagedResult<object>(items, paged.Page, paged.PageSize, paged.TotalCount));
            }
            var list = await svc.ListAsync(ct);
            var all = new List<object>();
            foreach (var tenant in list) all.Add(SafeTenant(tenant, await svc.CountUsersAsync(tenant.Id, ct)));
            return Results.Ok(all);
        });
        tenants.MapGet("/platform/tenants/{id:guid}/domains", async (Guid id, HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var domains = await svc.ListDomainsAsync(id, ct);
            return Results.Ok(domains.Select(d => new { d.Id, d.TenantId, d.Domain, d.CreatedAtUtc }));
        });
        tenants.MapGet("/platform/tenants/{id:guid}/users", async (Guid id, HttpContext ctx, AccountService accounts, int page = 1, int pageSize = 20, string? search = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok(await accounts.ListUsersPagedAsync(id, page, pageSize, search, ct));
        });
        tenants.MapGet("/platform/plans", async (HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok((await svc.ListPlansAsync(ct)).Select(SafePlan));
        });
        tenants.MapPost("/platform/plans", async (PlanRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var plan = await svc.CreatePlanAsync(req.Code, req.Name, req.MaxUsers, req.FeaturesJson, req.IsActive, tc.UserId, ct);
            return Results.Created($"/api/app/platform/plans/{plan.Id}", SafePlan(plan));
        });
        tenants.MapPut("/platform/plans/{id:guid}", async (Guid id, PlanUpdateRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var plan = await svc.UpdatePlanAsync(id, req.Name, req.MaxUsers, req.FeaturesJson, req.IsActive, tc.UserId, ct);
            return Results.Ok(SafePlan(plan));
        });
        tenants.MapPost("/platform/plans/{id:guid}/activate", async (Guid id, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var plan = await svc.SetPlanActiveAsync(id, true, tc.UserId, ct);
            return Results.Ok(SafePlan(plan));
        });
        tenants.MapPost("/platform/plans/{id:guid}/deactivate", async (Guid id, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var plan = await svc.SetPlanActiveAsync(id, false, tc.UserId, ct);
            return Results.Ok(SafePlan(plan));
        });
        tenants.MapGet("/platform/tenants/{id:guid}/usage", async (Guid id, HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok(await svc.GetUsageAsync(id, ct));
        });
        tenants.MapGet("/platform/audit", async (HttpContext ctx, IAuditService audit, int limit = 200, int page = 1, int pageSize = 20, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            if (PagingQuery.WantsPaging(ctx))
                return Results.Ok(await audit.ListPagedAsync(null, page, pageSize, action, actorUserId, fromUtc, toUtc, outcome, search, ct));
            return Results.Ok(await audit.ListAsync(null, Math.Clamp(limit, 1, 200), ct: ct));
        });
        tenants.MapPost("/tenants/{id:guid}/provision", async (Guid id, ProvisionTenantRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var result = await svc.ProvisionAsync(id, req.PlanCode, req.OwnerEmail, req.OwnerName ?? req.OwnerEmail, req.LegalCategory, req.RequiredDocuments, req.Locale, tc.UserId, ct);
            return Results.Ok(new { tenant = new { result.Tenant.Id, result.Tenant.Code, result.Tenant.Status, result.Tenant.Country, result.Tenant.Currency, result.Tenant.TimeZone, result.Tenant.DefaultLanguage, result.Tenant.SupportedLanguages }, result.OwnerUserId, invitationId = result.Invitation.Id, result.Invitation.ExpiresAtUtc });
        });
        tenants.MapPost("/tenants/{id:guid}/domains", async (Guid id, DomainRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok(await svc.AddDomainAsync(id, req.Domain, tc.UserId, ct));
        });
        tenants.MapPost("/tenants/{id:guid}/suspend", async (Guid id, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var t = await svc.SuspendAsync(id, tc.UserId, ct);
            return Results.Ok(new { t.Id, t.Status });
        });
        tenants.MapPost("/tenants/{id:guid}/reactivate", async (Guid id, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var t = await svc.ReactivateAsync(id, tc.UserId, ct);
            return Results.Ok(new { t.Id, t.Status });
        });
        tenants.MapPost("/tenants/{id:guid}/retire", async (Guid id, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var t = await svc.RetireAsync(id, tc.UserId, ct);
            return Results.Ok(new { t.Id, t.Status });
        });
        tenants.MapGet("/tenants/current/profile", async (HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            var t = await svc.GetCurrentProfileAsync(ctx.RequireTenant(), ct);
            return Results.Ok(new { t.Id, t.Code, t.Name, t.LegalName, t.RegistrationDetails, t.Status, t.Country, t.Currency, t.TimeZone, t.DefaultLanguage, t.SupportedLanguages, t.PlanCode, t.MaxUsers, t.CreatedAtUtc, t.UpdatedAtUtc });
        });
        tenants.MapPut("/tenants/current/profile", async (TenantProfileUpdateRequest req, HttpContext ctx, TenantService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            var t = await svc.UpdateCurrentProfileAsync(ctx.RequireTenant(), req.Name, req.LegalName, req.RegistrationDetails, req.DefaultLanguage, req.TimeZone, tc.UserId, ct);
            return Results.Ok(new { t.Id, t.Code, t.Name, t.LegalName, t.RegistrationDetails, t.Status, t.Country, t.Currency, t.TimeZone, t.DefaultLanguage, t.SupportedLanguages, t.PlanCode, t.MaxUsers, t.UpdatedAtUtc });
        });
        tenants.MapGet("/tenants/current/domains", async (HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            var domains = await svc.ListDomainsAsync(ctx.RequireTenant(), ct);
            return Results.Ok(domains.Select(d => new { d.Id, d.TenantId, d.Domain, d.CreatedAtUtc }));
        });
        tenants.MapGet("/tenants/current/usage", async (HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersRead);
            return Results.Ok(await svc.GetUsageAsync(ctx.RequireTenant(), ct));
        });
        tenants.MapGet("/tenants/current/legal-document-requirements", async (HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            return Results.Ok(await svc.ListLegalDocumentRequirementsAsync(ctx.RequireTenant(), ct));
        });
        tenants.MapPost("/tenants/current/legal-document-requirements", async (LegalDocumentRequirementInput req, HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            return Results.Ok(await svc.AddLegalDocumentRequirementAsync(ctx.RequireTenant(), req.Category, req.DocumentName, req.IsRequired, ct));
        });
        tenants.MapPut("/tenants/current/legal-document-requirements/{id:guid}", async (Guid id, LegalDocumentRequirementInput req, HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            return Results.Ok(await svc.UpdateLegalDocumentRequirementAsync(ctx.RequireTenant(), id, req.Category, req.DocumentName, req.IsRequired, ct));
        });
        tenants.MapDelete("/tenants/current/legal-document-requirements/{id:guid}", async (Guid id, HttpContext ctx, TenantService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            await svc.DeleteLegalDocumentRequirementAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true });
        });

        var users = app.MapGroup("/api/app");
        users.MapGet("/users", async (HttpContext ctx, AccountService svc, int page = 1, int pageSize = 20, string? search = null, string? status = null, string? roleCode = null, Guid? orgUnitId = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersRead);
            var tenantId = ctx.RequireTenant();
            if (PagingQuery.WantsPaging(ctx))
                return Results.Ok(await svc.ListUsersPagedFilteredAsync(tenantId, page, pageSize, search, status, roleCode, orgUnitId, sortBy, sortDir, ct));
            return Results.Ok(await svc.ListUsersAsync(tenantId, ct));
        });
        users.MapPost("/invitations", async (CreateInvitationRequest req, HttpContext ctx, AccountService svc, OrganizationService orgSvc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.InvitationsManage);
            var tenantId = ctx.RequireTenant();
            var created = await svc.CreateInvitationAsync(tenantId, req.Email, req.EmployeeId, req.RoleId, req.DataScope ?? "Own", req.OrgUnitId, req.Locale, tc.UserId, ct);
            if (req.OrgUnitId.HasValue && !string.IsNullOrWhiteSpace(req.EmployeeId))
            {
                try
                {
                    await orgSvc.TransferAsync(tenantId, req.EmployeeId!, req.EmployeeId, req.OrgUnitId.Value, req.PositionId, DateOnly.FromDateTime(DateTime.UtcNow), "Invitation", tc.UserId, ct);
                }
                catch (ErpException) { }
            }
            return Results.Ok(new { created.Invitation.Id, created.Invitation.Email, created.Invitation.EmployeeId, created.Invitation.RoleId, created.Invitation.DataScope, created.Invitation.Status, created.Invitation.ExpiresAtUtc });
        });
        users.MapGet("/invitations", async (HttpContext ctx, AccountService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.InvitationsManage);
            return Results.Ok(await svc.ListInvitationsAsync(ctx.RequireTenant(), ct));
        });
        users.MapPost("/invitations/{id:guid}/cancel", async (Guid id, HttpContext ctx, AccountService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.InvitationsManage);
            var invitation = await svc.CancelInvitationAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { invitation.Id, invitation.Status });
        });
        users.MapPost("/invitations/{id:guid}/resend", async (Guid id, HttpContext ctx, AccountService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.InvitationsManage);
            var created = await svc.ResendInvitationAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { created.Invitation.Id, created.Invitation.Status, created.Invitation.ExpiresAtUtc });
        });
        users.MapPost("/invitations/accept", async (AcceptInvitationRequest req, AccountService svc, CancellationToken ct) =>
        {
            var (user, membership, invitation) = await svc.AcceptInvitationAsync(req.Token, req.DisplayName, req.Password, req.PreferredLanguage, ct, req.PhoneNumber);
            return Results.Ok(new { user = SafeUser(user), membershipId = membership.Id, tenantId = membership.TenantId, membershipStatus = membership.Status });
        });
        foreach (var action in new[] { "suspend", "disable", "reactivate", "terminate" })
        {
            users.MapPost($"/users/{{id:guid}}/{action}", async (Guid id, TransitionUserRequest? req, HttpContext ctx, AccountService svc, ITenantContext tc, CancellationToken ct) =>
            {
                await ctx.RequirePermissionAsync(Permissions.UsersManage);
                var tenantId = ctx.RequireTenant();
                var user = action switch
                {
                    "suspend" => await svc.SuspendAsync(tenantId, id, tc.UserId, req?.Reason, ct),
                    "disable" => await svc.DisableAsync(tenantId, id, tc.UserId, req?.Reason, ct),
                    "reactivate" => await svc.ReactivateAsync(tenantId, id, tc.UserId, req?.Reason, ct),
                    _ => await svc.TerminateAsync(tenantId, id, tc.UserId, req?.Reason, ct)
                };
                return Results.Ok(SafeUser(user));
            });
        }
        users.MapPut("/users/me/preferences", async (PreferencesRequest req, HttpContext ctx, AccountService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var user = await svc.UpdatePreferencesAsync(tc.UserId!.Value, req.Language, ct);
            return Results.Ok(SafeUser(user));
        });

        var support = app.MapGroup("/api/app");
        support.MapPost("/platform/support-access/grants", async (SupportGrantRequest req, HttpContext ctx, SupportAccessService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            var grant = await svc.RequestAsync(req.TenantId, req.SupportEngineerUserId, tc.UserId!.Value, req.Purpose, req.ScopePermissions, req.ExpiresAtUtc, ct);
            return Results.Ok(grant);
        });
        support.MapGet("/platform/support-access/grants", async (HttpContext ctx, SupportAccessService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.TenantsManage);
            return Results.Ok(await svc.ListAllAsync(ct));
        });
        support.MapGet("/support-access/grants", async (HttpContext ctx, SupportAccessService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SupportAccessManage);
            return Results.Ok(await svc.ListAsync(ctx.RequireTenant(), ct));
        });
        support.MapPost("/support-access/grants/{id:guid}/approve", async (Guid id, ApproveGrantRequest req, HttpContext ctx, SupportAccessService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SupportAccessManage);
            var grant = await svc.ApproveAsync(ctx.RequireTenant(), id, req.ApprovedByUserId, ct);
            return Results.Ok(new { grant.Id, grant.Status, grant.ExpiresAtUtc });
        });
        support.MapPost("/support-access/grants/{id:guid}/revoke", async (Guid id, RevokeGrantRequest req, HttpContext ctx, SupportAccessService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SupportAccessManage);
            var grant = await svc.RevokeAsync(ctx.RequireTenant(), id, tc.UserId ?? Guid.Empty, req.Reason, ct);
            return Results.Ok(new { grant.Id, grant.Status, grant.RevokedAtUtc });
        });
        support.MapPost("/support-access/grants/{id:guid}/assume", async (Guid id, HttpContext ctx, SupportAccessService svc, ITokenService tokens, IUserRepository users, IAuditService audit, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var grant = await svc.GetAsync(tc.TenantId ?? throw new ErpException(403, ErrorCodes.TenantContextRequired, "Tenant context required."), id, ct);
            if (grant.SupportEngineerUserId != tc.UserId!.Value) throw new ErpException(403, ErrorCodes.PermissionDenied, "Only the assigned support engineer can assume this grant.", null, preserveMessage: true);
            var active = await svc.ValidateActiveAsync(grant.TenantId, id, tc.UserId!.Value, Permissions.UsersRead, ct);
            if (!active) throw new ErpException(403, ErrorCodes.SupportGrantExpired, "Support grant is expired or revoked.");
            var user = await users.GetByIdAsync(tc.UserId!.Value, ct) ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "User not found.");
            var expiry = DateTime.UtcNow.AddMinutes(15);
            var access = tokens.GenerateAccessToken(user, grant.TenantId, null, tc.SessionId, false, grant.Id, expiry);
            await audit.AppendAsync(grant.TenantId, "support.assume", "SupportAccessGrant", grant.Id.ToString(), actorUserId: tc.UserId, details: new { grant.Id, scope = grant.ScopePermissionsCsv, expiresAtUtc = expiry }, ct: ct);
            return Results.Ok(new { accessToken = access, expiresAtUtc = expiry, tenantId = grant.TenantId, supportGrantId = grant.Id });
        });
        support.MapPost("/platform/support-access/grants/{id:guid}/assume", async (Guid id, Guid tenantId, HttpContext ctx, SupportAccessService svc, ITokenService tokens, IUserRepository users, IAuditService audit, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var grant = await svc.GetAsync(tenantId, id, ct);
            if (grant.SupportEngineerUserId != tc.UserId!.Value) throw new ErpException(403, ErrorCodes.PermissionDenied, "Only the assigned support engineer can assume this grant.", null, preserveMessage: true);
            var active = await svc.ValidateActiveAsync(tenantId, id, tc.UserId!.Value, Permissions.UsersRead, ct);
            if (!active) throw new ErpException(403, ErrorCodes.SupportGrantExpired, "Support grant is expired or revoked.");
            var user = await users.GetByIdAsync(tc.UserId!.Value, ct) ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "User not found.");
            var expiry = DateTime.UtcNow.AddMinutes(15);
            var access = tokens.GenerateAccessToken(user, grant.TenantId, null, tc.SessionId, false, grant.Id, expiry);
            await audit.AppendAsync(grant.TenantId, "support.assume", "SupportAccessGrant", grant.Id.ToString(), actorUserId: tc.UserId, details: new { grant.Id, scope = grant.ScopePermissionsCsv, expiresAtUtc = expiry }, ct: ct);
            return Results.Ok(new { accessToken = access, expiresAtUtc = expiry, tenantId = grant.TenantId, supportGrantId = grant.Id });
        });
    }
}
