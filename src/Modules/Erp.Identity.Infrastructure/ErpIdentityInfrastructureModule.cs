using Erp.Application;
using Erp.Modules.Identity;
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
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpIdentityModule))]
public sealed class ErpIdentityInfrastructureModule : AbpModule
{
    public const string ModuleName = "Identity.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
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