using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Api;

public static class EndpointsOrgAuthConfig
{
    public static void MapOrgAuthConfig(this WebApplication app)
    {
        var org = app.MapGroup("/api/app/org");
        org.MapGet("/units", async (HttpContext ctx, OrganizationService svc, AuthorizationService authzService, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            var tenantId = ctx.RequireTenant();
            var units = await svc.ListUnitsAsync(tenantId, ct);
            var allowedIds = await authzService.GetAllowedOrganizationUnitIdsAsync(tenantId, tc.MembershipId, ct);
            if (allowedIds is not null) units = units.Where(u => allowedIds.Contains(u.Id)).ToList();
            return Results.Ok(units);
        });
        org.MapPost("/units", async (CreateOrgUnitRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            var unit = await svc.CreateUnitAsync(ctx.RequireTenant(), req.Type, req.Code, req.Name, req.ParentId, tc.UserId, ct);
            return Results.Created($"/api/app/org/units/{unit.Id}", unit);
        });
        org.MapPut("/units/{id:guid}", async (Guid id, UpdateOrgUnitRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            return Results.Ok(await svc.UpdateUnitAsync(ctx.RequireTenant(), id, req.Type, req.Code, req.Name, req.ParentId, tc.UserId, ct));
        });
        org.MapDelete("/units/{id:guid}", async (Guid id, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            await svc.DeleteUnitAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        org.MapGet("/positions", async (HttpContext ctx, OrganizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            return Results.Ok(await svc.ListPositionsAsync(ctx.RequireTenant(), ct));
        });
        org.MapPost("/positions", async (CreatePositionRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            var p = await svc.CreatePositionAsync(ctx.RequireTenant(), req.Code, req.Title, req.Grade, req.OrganizationUnitId, tc.UserId, ct);
            return Results.Created($"/api/app/org/positions/{p.Id}", p);
        });
        org.MapPut("/positions/{id:guid}", async (Guid id, UpdatePositionRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            return Results.Ok(await svc.UpdatePositionAsync(ctx.RequireTenant(), id, req.Code, req.Title, req.Grade, req.OrganizationUnitId, tc.UserId, ct));
        });
        org.MapDelete("/positions/{id:guid}", async (Guid id, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            await svc.DeletePositionAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        org.MapPost("/transfers", async (TransferRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            var a = await svc.TransferAsync(ctx.RequireTenant(), req.EmployeeReference, req.EmployeeName, req.TargetOrgUnitId, req.PositionId, req.EffectiveFrom, req.Reason, tc.UserId, ct);
            return Results.Ok(a);
        });
        org.MapGet("/employees/{reference}/assignment", async (string reference, DateOnly? asOf, HttpContext ctx, OrganizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            return Results.Ok(await svc.GetAssignmentAsOfAsync(ctx.RequireTenant(), reference, asOf ?? DateOnly.FromDateTime(DateTime.UtcNow), ct));
        });
        org.MapGet("/employees/{reference}/assignments", async (string reference, HttpContext ctx, OrganizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            return Results.Ok(await svc.GetAssignmentHistoryAsync(ctx.RequireTenant(), reference, ct));
        });
        org.MapPut("/reporting/{id:guid}/end", async (Guid id, EndReportingRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            return Results.Ok(await svc.EndReportingAsync(ctx.RequireTenant(), id, req.EffectiveTo, tc.UserId, ct));
        });
        org.MapDelete("/reporting/{id:guid}", async (Guid id, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            await svc.DeleteReportingAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        org.MapGet("/reporting", async (HttpContext ctx, OrganizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            return Results.Ok(await svc.ListReportingAsync(ctx.RequireTenant(), ct));
        });
        org.MapPost("/reporting", async (ReportingRequest req, HttpContext ctx, OrganizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationManage);
            var r = await svc.CreateReportingAsync(ctx.RequireTenant(), req.EmployeeReference, req.ManagerEmployeeReference, req.RelationshipType, req.EffectiveFrom, req.EffectiveTo, req.IsActing, req.IsDelegated, tc.UserId, ct);
            return Results.Ok(r);
        });
        org.MapGet("/employees/{reference}/reporting", async (string reference, DateOnly? asOf, HttpContext ctx, OrganizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.OrganizationRead);
            return Results.Ok(await svc.GetReportingAsOfAsync(ctx.RequireTenant(), reference, asOf ?? DateOnly.FromDateTime(DateTime.UtcNow), ct));
        });

        var authz = app.MapGroup("/api/app");
        authz.MapGet("/roles", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListRolesAsync(ctx.RequireTenant(), ct));
        });
        authz.MapPost("/roles", async (CreateRoleRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            var role = await svc.CreateRoleAsync(ctx.RequireTenant(), req.Code, req.Name, req.PermissionCodes ?? [], tc.UserId, ct);
            return Results.Created($"/api/app/roles/{role.Id}", role);
        });
        authz.MapGet("/roles/{id:guid}/permissions", async (Guid id, HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.GetRolePermissionsAsync(ctx.RequireTenant(), id, ct));
        });
        authz.MapPut("/roles/{id:guid}", async (Guid id, UpdateRoleRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.UpdateRoleAsync(ctx.RequireTenant(), id, req.Name, req.PermissionCodes ?? [], tc.UserId, ct));
        });
        authz.MapDelete("/roles/{id:guid}", async (Guid id, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            await svc.DeleteRoleAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        authz.MapGet("/permissions", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListPermissionsAsync(ct));
        });
        authz.MapGet("/roles/assignments", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListAssignmentsAsync(ctx.RequireTenant(), ct));
        });
        authz.MapPost("/roles/assignments", async (AssignRoleRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.AssignRoleAsync(ctx.RequireTenant(), req.MembershipId, req.RoleId, req.DataScope, req.OrgUnitId, tc.UserId, ct));
        });
        authz.MapDelete("/roles/assignments/{id:guid}", async (Guid id, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            await svc.RemoveAssignmentAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { removed = true, id });
        });
        authz.MapGet("/approval-limits", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListLimitsAsync(ctx.RequireTenant(), ct));
        });
        authz.MapPost("/approval-limits", async (ApprovalLimitRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.CreateApprovalLimitAsync(ctx.RequireTenant(), req.RoleId, req.PositionId, req.UserId, req.Currency ?? "BDT", req.MaxAmount, tc.UserId, ct));
        });
        authz.MapPut("/approval-limits/{id:guid}", async (Guid id, ApprovalLimitRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.UpdateApprovalLimitAsync(ctx.RequireTenant(), id, req.RoleId, req.PositionId, req.UserId, req.Currency ?? "BDT", req.MaxAmount, tc.UserId, ct));
        });
        authz.MapDelete("/approval-limits/{id:guid}", async (Guid id, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            await svc.RemoveApprovalLimitAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });
        authz.MapGet("/delegations", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListDelegationsAsync(ctx.RequireTenant(), ct));
        });
        authz.MapPost("/delegations", async (DelegationRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.CreateDelegationAsync(ctx.RequireTenant(), req.DelegatorMembershipId, req.DelegateMembershipId, req.StartsAtUtc, req.EndsAtUtc, req.ScopeJson, tc.UserId, ct));
        });
        authz.MapPut("/delegations/{id:guid}", async (Guid id, DelegationRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.UpdateDelegationAsync(ctx.RequireTenant(), id, req.DelegatorMembershipId, req.DelegateMembershipId, req.StartsAtUtc, req.EndsAtUtc, req.ScopeJson, tc.UserId, ct));
        });
        authz.MapPost("/delegations/{id:guid}/revoke", async (Guid id, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            await svc.RevokeDelegationAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { revoked = true, id });
        });
        authz.MapGet("/data-access-policies", async (HttpContext ctx, AuthorizationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationRead);
            return Results.Ok(await svc.ListDataAccessPoliciesAsync(ctx.RequireTenant(), ct));
        });
        authz.MapPost("/data-access-policies", async (DataPolicyRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.CreateDataAccessPolicyAsync(ctx.RequireTenant(), req.RoleId, req.MembershipId, req.ResourceType, req.DataScope, req.ConditionsJson, tc.UserId, ct));
        });
        authz.MapPut("/data-access-policies/{id:guid}", async (Guid id, DataPolicyRequest req, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            return Results.Ok(await svc.UpdateDataAccessPolicyAsync(ctx.RequireTenant(), id, req.RoleId, req.MembershipId, req.ResourceType, req.DataScope, req.ConditionsJson, tc.UserId, ct));
        });
        authz.MapDelete("/data-access-policies/{id:guid}", async (Guid id, HttpContext ctx, AuthorizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuthorizationManage);
            await svc.DeleteDataAccessPolicyAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });

        var cfg = app.MapGroup("/api/app/config");
        cfg.MapGet("/definitions", async (HttpContext ctx, ConfigurationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            return Results.Ok(await svc.ListDefinitionsAsync(ct));
        });
        cfg.MapPost("/definitions", async (ConfigDefinitionRequest req, HttpContext ctx, ConfigurationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            var def = new ConfigurationDefinition { Key = req.Key, DisplayNameKey = req.DisplayNameKey, DescriptionKey = req.DescriptionKey ?? req.DisplayNameKey, DataType = req.DataType, DefaultValue = req.DefaultValue, AllowedScopesCsv = req.AllowedScopesCsv ?? "Platform,Tenant", IsOverridable = req.IsOverridable, IsMandatoryMinimum = req.IsMandatoryMinimum, ValidationPattern = req.ValidationPattern, Sensitivity = req.Sensitivity ?? "Public" };
            return Results.Ok(await svc.CreateDefinitionAsync(def, tc.UserId, ct));
        });
        cfg.MapPut("/values", async (ConfigSetRequest req, HttpContext ctx, ConfigurationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            Guid? tenantId;
            if (string.Equals(req.Scope, "Platform", StringComparison.OrdinalIgnoreCase))
            {
                await ctx.RequirePlatformAdminAsync();
                tenantId = null;
            }
            else
            {
                await ctx.RequirePermissionAsync(Permissions.ConfigManage);
                tenantId = ctx.RequireTenant();
            }
            var value = await svc.SetValueAsync(tenantId, req.Key, req.Scope, req.ScopeReference ?? string.Empty, req.Value, req.EffectiveFromUtc, tc.UserId, ct);
            return Results.Ok(new { value.Id, value.Key, value.Scope, value.ScopeReference, value.Value, value.EffectiveFromUtc, value.EffectiveToUtc, value.Version });
        });
        cfg.MapGet("/resolve", async (string key, string? branch, string? module, HttpContext ctx, ConfigurationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            Guid? tenantId = tc.TenantId;
            if (!tenantId.HasValue) throw new ErpException(403, ErrorCodes.TenantContextRequired, "Tenant context required.");
            return Results.Ok(await svc.ResolveAsync(tenantId, key, branch, module, tc.UserId, ct));
        });
        cfg.MapGet("/history", async (string key, HttpContext ctx, ConfigurationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigRead);
            return Results.Ok(await svc.GetHistoryAsync(tc.TenantId, key, ct));
        });
        cfg.MapGet("/platform-values", async (HttpContext ctx, ConfigurationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var definitions = await svc.ListDefinitionsAsync(ct);
            var result = new List<object>();
            foreach (var def in definitions.OrderBy(d => d.Key))
            {
                var resolved = await svc.ResolveAsync(null, def.Key, null, null, null, ct);
                result.Add(new
                {
                    def.Key,
                    def.DisplayNameKey,
                    def.DescriptionKey,
                    def.DataType,
                    def.DefaultValue,
                    def.AllowedScopesCsv,
                    def.IsOverridable,
                    def.IsMandatoryMinimum,
                    def.ValidationPattern,
                    def.Sensitivity,
                    resolved.Value,
                    resolved.SourceScope,
                    resolved.Version
                });
            }
            return Results.Ok(result);
        });

        var ui = app.MapGroup("/api/app");
        ui.MapGet("/ui/theme", async (HttpContext ctx, ConfigurationService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var definitions = await svc.ListDefinitionsAsync(ct);
            if (!definitions.Any(d => d.Key == "UI:Theme")) return Results.Ok(new { theme = "warm" });
            var resolved = await svc.ResolveAsync(null, "UI:Theme", null, null, null, ct);
            return Results.Ok(new { theme = string.IsNullOrWhiteSpace(resolved.Value) ? "warm" : resolved.Value });
        });
        ui.MapPut("/platform/ui/theme", async (UiThemeRequest req, HttpContext ctx, ConfigurationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePlatformAdminAsync();
            var allowed = new[] { "warm", "indigo", "ocean", "crimson", "mustard", "teal" };
            var theme = (req.Theme ?? string.Empty).Trim().ToLowerInvariant();
            if (!allowed.Contains(theme)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unknown UI theme.");
            var definitions = await svc.ListDefinitionsAsync(ct);
            if (!definitions.Any(d => d.Key == "UI:Theme"))
            {
                await svc.CreateDefinitionAsync(new ConfigurationDefinition
                {
                    Key = "UI:Theme",
                    DisplayNameKey = "config.ui.theme",
                    DescriptionKey = "config.ui.theme",
                    DataType = "string",
                    DefaultValue = "warm",
                    AllowedScopesCsv = "Platform",
                    IsOverridable = false,
                    IsMandatoryMinimum = false,
                    Sensitivity = "Public"
                }, tc.UserId, ct);
            }
            await svc.SetValueAsync(null, "UI:Theme", "Platform", string.Empty, theme, null, tc.UserId, ct);
            return Results.Ok(new { theme });
        });

        var secrets = app.MapGroup("/api/app/secrets");
        secrets.MapGet("", async (HttpContext ctx, SecretService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SecretsManage);
            var list = await svc.ListAsync(ctx.RequireTenant(), ct);
            return Results.Ok(list.Select(s => new { s.Id, s.Name, s.ProviderKey, s.MaskedHint, s.Version, s.LastRotatedAtUtc, s.IsRevoked, s.CreatedAtUtc }));
        });
        secrets.MapPost("", async (SecretSaveRequest req, HttpContext ctx, SecretService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SecretsManage);
            var r = await svc.SaveAsync(ctx.RequireTenant(), req.Name, req.ProviderKey ?? req.Name, req.Value, tc.UserId, ct);
            return Results.Ok(new { r.Id, r.Name, r.ProviderKey, r.MaskedHint, r.Version, r.LastRotatedAtUtc });
        });
        secrets.MapPost("/{id:guid}/rotate", async (Guid id, SecretRotateRequest req, HttpContext ctx, SecretService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.SecretsManage);
            var r = await svc.RotateAsync(ctx.RequireTenant(), id, req.Value, tc.UserId, ct);
            return Results.Ok(new { r.Id, r.Name, r.MaskedHint, r.Version, r.LastRotatedAtUtc });
        });
    }
}
