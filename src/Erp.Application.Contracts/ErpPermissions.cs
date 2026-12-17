using System.Reflection;
using System.Security.Claims;
using Erp.Domain.Entities;
using Erp.Domain.Localization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Erp.Application;

/// <summary>
/// Registers every existing ERP permission code in ABP's permission definition
/// catalog. The existing role/scope/ABAC/approval-limit engine remains the
/// source of truth; ABP definitions provide a unified catalog and metadata.
/// </summary>
public sealed class ErpPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public const string GroupName = "ErpCore";

    public static IReadOnlyList<string> AllPermissionCodes { get; } = typeof(Permissions)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(GroupName, L("Permission:ErpCore"));
        foreach (var code in AllPermissionCodes)
        {
            var side = code.StartsWith("platform.", StringComparison.OrdinalIgnoreCase)
                ? MultiTenancySides.Host
                : MultiTenancySides.Tenant;
            group.AddPermission(code, L("Permission:" + code), side);
        }
    }

    private static LocalizableString L(string name) => LocalizableString.Create<ErpResource>(name);
}

/// <summary>
/// Bridges ABP's <see cref="IPermissionChecker"/> to the ERP authorization
/// service so ABP-aware code and existing endpoints make the same decision.
/// </summary>
public sealed class ErpPermissionChecker : IPermissionChecker
{
    private readonly IAuthorizationService _authorizationService;
    private readonly ITenantContext _tenantContext;
    private readonly IUserRepository _users;

    public ErpPermissionChecker(
        IAuthorizationService authorizationService,
        ITenantContext tenantContext,
        IUserRepository users)
    {
        _authorizationService = authorizationService;
        _tenantContext = tenantContext;
        _users = users;
    }

    public async Task<bool> IsGrantedAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;

        if (name.StartsWith("platform.", StringComparison.OrdinalIgnoreCase))
        {
            if (!_tenantContext.UserId.HasValue) return false;
            var user = await _users.GetByIdAsync(_tenantContext.UserId.Value);
            return user is { IsPlatformAdmin: true, MfaEnabled: true };
        }

        if (!_tenantContext.TenantId.HasValue || !_tenantContext.UserId.HasValue) return false;
        var decision = await _authorizationService.AuthorizeAsync(
            _tenantContext.TenantId.Value,
            _tenantContext.UserId.Value,
            _tenantContext.MembershipId,
            name);
        return decision.Allowed;
    }

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? principal, string name)
    {
        if (principal?.Identity?.IsAuthenticated != true) return Task.FromResult(false);
        return IsGrantedAsync(name);
    }

    public async Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = await IsGrantedAsync(name)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Prohibited;
        }
        return result;
    }

    public async Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? principal, string[] names)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return new MultiplePermissionGrantResult(names, PermissionGrantResult.Prohibited);
        }
        return await IsGrantedAsync(names);
    }
}
