using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Identity;
using Erp.Modules.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;

namespace Erp.Modules.Identity.Infrastructure;

/// <summary>
/// Registers the ABP Identity store/repository bridge over the existing ERP
/// identity tables. Existing custom MFA/session/recovery services remain
/// authoritative while credential verification flows through ABP Identity
/// UserManager and no duplicate user/role tables are created.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpIdentityModule), typeof(ErpInfrastructureModule))]
public sealed class ErpIdentityInfrastructureModule : AbpModule
{
    public const string ModuleName = "Identity.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, IdentityModelConfiguration>();
        context.Services.AddSingleton<IErpModelConfiguration, PlatformAdminModelConfiguration>();
        context.Services.AddScoped<IUserRepository, UserRepository>();
        context.Services.AddScoped<IPasswordRecoveryTokenRepository, PasswordRecoveryTokenRepository>();
        context.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        context.Services.AddScoped<ITenantMembershipRepository, TenantMembershipRepository>();
        context.Services.AddScoped<IInvitationRepository, InvitationRepository>();
        context.Services.AddScoped<IRoleRepository, RoleRepository>();
        context.Services.AddScoped<IPermissionRepository, PermissionRepository>();
        context.Services.AddScoped<IRoleAssignmentRepository, RoleAssignmentRepository>();
        context.Services.AddScoped<IDataAccessPolicyRepository, DataAccessPolicyRepository>();
        context.Services.AddScoped<IApprovalLimitRepository, ApprovalLimitRepository>();
        context.Services.AddScoped<IDelegationRepository, DelegationRepository>();

        context.Services.AddScoped<ErpIdentityStoreAdapter>();
        context.Services.AddScoped<IIdentityUserRepository, ErpIdentityUserRepository>();
        context.Services.AddScoped<IIdentityRoleRepository, ErpIdentityRoleRepository>();

        context.Services.AddOptions();
        context.Services.AddScoped<ILookupNormalizer, UpperInvariantLookupNormalizer>();
        context.Services.AddScoped<IdentityErrorDescriber>();
        context.Services.AddScoped<IPasswordHasher<IdentityUser>, ErpIdentityPasswordHasher>();
        context.Services.AddScoped<IdentityUserStore>();
        context.Services.AddScoped<IUserStore<IdentityUser>>(sp => sp.GetRequiredService<IdentityUserStore>());
        context.Services.AddScoped<UserManager<IdentityUser>>();
        context.Services.AddScoped<IIdentityCredentialVerifier, AbpIdentityCredentialVerifier>();
        context.Services.AddScoped<IOpenIddictTokenStore<ErpOpenIddictToken>, ErpOpenIddictTokenStore>();
        context.Services.AddSingleton<IOpenIddictApplicationStore<ErpOpenIddictApplication>, ErpOpenIddictApplicationStore>();
    }
}