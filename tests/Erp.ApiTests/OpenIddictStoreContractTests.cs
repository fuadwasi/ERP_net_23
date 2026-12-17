using System.Net;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class OpenIddictStoreContractTests
{
    private readonly ApiTestFixture _fx;
    public OpenIddictStoreContractTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task OpenIddictTokenStore_WhenSessionCreatedAndRevoked_UsesExistingUserSessionsTable()
    {
        var email = $"oidc-store-{Guid.NewGuid():N}@example.test";
        var liveToken = await _fx.CreateDemoTenantUserTokenAsync(email);
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var user = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.NormalizedEmail == email);
        var store = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenStore<ErpOpenIddictToken>>();
        Assert.IsType<ErpOpenIddictTokenStore>(store);

        var token = await store.InstantiateAsync(default);
        await store.SetSubjectAsync(token, user.Id.ToString("D"), default);
        await store.SetReferenceIdAsync(token, "oidc-store-reference-" + Guid.NewGuid().ToString("N"), default);
        await store.SetExpirationDateAsync(token, DateTimeOffset.UtcNow.AddMinutes(30), default);
        await store.SetStatusAsync(token, OpenIddictConstants.Statuses.Valid, default);
        await store.CreateAsync(token, default);

        var persisted = await db.UserSessions.IgnoreQueryFilters().SingleAsync(s => s.Id == Guid.Parse(token.Id));
        Assert.Equal(user.Id, persisted.UserId);
        Assert.Equal(token.ReferenceId, persisted.RefreshTokenHash);
        Assert.Null(persisted.RevokedAtUtc);

        var found = await store.FindByReferenceIdAsync(token.ReferenceId!, default);
        Assert.NotNull(found);
        Assert.Equal(token.Id, found!.Id);
        Assert.Equal(OpenIddictConstants.Statuses.Valid, found.Status);

        var before = await _fx.SendAsync(HttpMethod.Get, "/connect/memberships", null, liveToken);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var revoked = await store.RevokeBySubjectAsync(user.Id.ToString("D"), default);
        Assert.True(revoked >= 1);

        db.ChangeTracker.Clear();
        var after = await db.UserSessions.IgnoreQueryFilters().SingleAsync(s => s.Id == Guid.Parse(token.Id));
        Assert.NotNull(after.RevokedAtUtc);
        var foundAfter = await store.FindByIdAsync(token.Id, default);
        Assert.Equal(OpenIddictConstants.Statuses.Revoked, foundAfter!.Status);

        // Existing ERP access-token/session validation must reject the revoked session family.
        var afterCall = await _fx.SendAsync(HttpMethod.Get, "/connect/memberships", null, liveToken);
        Assert.Equal(HttpStatusCode.Unauthorized, afterCall.StatusCode);
    }

    [Fact]
    public async Task OpenIddictApplicationStore_WhenResolved_ExposesErpSpaClientContract()
    {
        using var scope = _fx.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationStore<ErpOpenIddictApplication>>();
        Assert.IsType<ErpOpenIddictApplicationStore>(store);

        var app = await store.FindByClientIdAsync("erp-spa", default);
        Assert.NotNull(app);
        Assert.Equal("erp-spa", await store.GetClientIdAsync(app!, default));
        Assert.Equal("ERP Core Platform", await store.GetDisplayNameAsync(app!, default));
        var permissions = await store.GetPermissionsAsync(app!, default);
        Assert.Contains(OpenIddictConstants.Permissions.GrantTypes.Password, permissions);
        Assert.Contains(OpenIddictConstants.Permissions.GrantTypes.RefreshToken, permissions);
        Assert.Contains(OpenIddictConstants.Permissions.Endpoints.Token, permissions);
        Assert.Equal(1, await store.CountAsync(default));
    }
}
