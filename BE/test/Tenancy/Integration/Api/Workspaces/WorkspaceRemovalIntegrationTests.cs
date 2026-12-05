namespace OnePortal.Tests.Tenancy.Integration.Api.Workspaces;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Entities.Tenancy;
using OnePortal.Persistence.Initialization;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Persistence;
using Xunit;
using static OnePortal.Tests.Tenancy.Integration.Fixtures.TenantApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class WorkspaceRemovalIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task PlatformRemoval_ScopesPurgeAndPreservesGlobalAccounts()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(admin, owner.Email, "landing", "quoting", "photoprint");
        var platform = $"/api/v1/platform/tenants/{tenant.Id}";
        var application = platform + "/applications/photoprint";
        using var lastAdmin = await admin.DeleteAsync(application + $"/members/{owner.Id}");
        lastAdmin.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var disable = await admin.DeleteAsync(application + "?purgeData=false");
        disable.EnsureSuccessStatusCode();
        using var inaccessible = await admin.GetAsync(Root(tenant, "photoprint") + "/products");
        inaccessible.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var reinstall = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, application, new { isEnabled = true, allowSelfRegistration = false });
        reinstall.EnsureSuccessStatusCode();
        using var purge = await admin.DeleteAsync(application + "?purgeData=true");
        purge.EnsureSuccessStatusCode();
        await fixture.WithTenantDatabaseAsync(tenant.Id, "photoprint", async database =>
        {
            (await database.PhotoProducts.AnyAsync()).Should().BeFalse();
            (await database.TenantMemberships.AnyAsync()).Should().BeFalse();
            return true;
        });
        using var otherApp = await admin.GetAsync(Root(tenant, "quoting") + "/templates");
        otherApp.EnsureSuccessStatusCode();
        using var afterPurge = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, application, new { isEnabled = true, allowSelfRegistration = false });
        afterPurge.EnsureSuccessStatusCode();
        using var wrong = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Delete, platform, new { confirmKey = "wrong" });
        wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var delete = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Delete, platform, new { confirmKey = tenant.Key });
        delete.EnsureSuccessStatusCode();
        using var missing = await admin.GetAsync(platform);
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var audit = await admin.GetAsync("/api/v1/platform/tenants/audit?tenantKey=" + tenant.Key);
        var actions = (await ValueAsync(audit)).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString());
        actions.Should().Contain(["WorkspaceCreated", "ApplicationDisabled", "ApplicationPurged", "WorkspaceDeleted"]);
        using var account = await admin.GetAsync("/api/v1/auth/me");
        account.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task LockedDefaultWorkspace_CanBePurgedWithoutRemovingPersonalOrItsData()
    {
        var isolated = new PostgresApiFixture();
        try
        {
            await isolated.InitializeAsync();
            var owner = await isolated.AddUserAsync("User", isPlatformAdmin: true);
            var personal = Tenant.Create("personal", "Personal");
            await isolated.WithDatabaseAsync(async database =>
            {
                database.Tenants.Add(personal);
                await database.SaveChangesAsync();
                return true;
            });
            foreach (var tenantId in new[] { TenantDefaults.QuotingId, personal.Id })
            {
                await isolated.WithTenantDatabaseAsync(tenantId, "quoting", async database =>
                {
                    database.QuotingProducts.Add(QuotingProduct.Create("PURGE-CHECK", "Keep only Personal", null, "Gói", 10_000, null, null));
                    await database.SaveChangesAsync();
                    return true;
                });
            }

            using var admin = isolated.CreateClientFor(owner.Id, "User");
            var path = $"/api/v1/platform/tenants/{TenantDefaults.QuotingId}";
            using var beforeLock = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Delete, path, new { confirmKey = "quoting-default", force = true });
            beforeLock.StatusCode.Should().Be(HttpStatusCode.Conflict);
            using var locked = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, path, new { name = "Legacy Quoting", isActive = false });
            locked.EnsureSuccessStatusCode();
            using var unconfirmed = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Delete, path, new { confirmKey = "quoting-default" });
            unconfirmed.StatusCode.Should().Be(HttpStatusCode.Conflict);
            using var removed = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Delete, path, new { confirmKey = "quoting-default", force = true });
            removed.StatusCode.Should().Be(HttpStatusCode.OK, await removed.Content.ReadAsStringAsync());

            await isolated.WithDatabaseAsync(async database =>
            {
                await DatabaseInitializer.SeedAsync(database);
                (await database.Tenants.AnyAsync(row => row.Id == TenantDefaults.QuotingId)).Should().BeFalse();
                (await database.QuotingProducts.AnyAsync()).Should().BeFalse();
                (await database.Users.AnyAsync(row => row.Id == owner.Id)).Should().BeTrue();
                return true;
            });
            await isolated.WithTenantDatabaseAsync(personal.Id, "quoting", async database =>
            {
                (await database.Tenants.AnyAsync(row => row.Id == personal.Id && row.IsActive)).Should().BeTrue();
                (await database.QuotingProducts.SingleAsync()).Code.Should().Be("PURGE-CHECK");
                return true;
            });
        }
        finally
        {
            await isolated.DisposeAsync();
        }
    }
}
