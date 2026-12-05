namespace OnePortal.Tests.Portal.Integration.Api.WorkspaceApplications;

using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Testing.Fixtures;
using Xunit;

[Collection(PostgresApiCollection.Name)]
public sealed class WorkspaceApplicationsIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Portal_OnlyListsReadyEnabledAppsForTheRequestedActiveWorkspace()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var visitor = fixture.CreateAnonymousClient();
        string[] apps = ["hrm", "landing", "photoprint", "quoting", "restaurant", "travel", "virtualfit"];
        var tenant = await CreateAsync(admin, owner.Email, apps);
        var other = await CreateAsync(admin, owner.Email, "quoting");
        var url = $"/api/v1/portal/workspaces/{tenant.Key}/applications";

        using var before = await visitor.GetAsync(url);
        before.EnsureSuccessStatusCode();
        before.Headers.CacheControl!.NoStore.Should().BeTrue();
        (await ValueAsync(before)).GetProperty("appKeys").EnumerateArray().Select(app => app.GetString())
            .Should().Equal(apps);

        using var disableApp = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put,
            $"/api/v1/platform/tenants/{tenant.Id}/applications/quoting", new { isEnabled = false, allowSelfRegistration = false });
        disableApp.EnsureSuccessStatusCode();
        await fixture.WithTenantDatabaseAsync(tenant.Id, "travel", async database =>
        {
            var travel = await database.TenantApplications.SingleAsync(app => app.AppKey == "travel");
            travel.MarkFailed();
            return await database.SaveChangesAsync();
        });
        using var updated = await visitor.GetAsync(url);
        updated.EnsureSuccessStatusCode();
        (await ValueAsync(updated)).GetProperty("appKeys").EnumerateArray().Select(app => app.GetString())
            .Should().Equal("hrm", "landing", "photoprint", "restaurant", "virtualfit");

        using var throughOtherTenant = await visitor.GetAsync(Root(other, "quoting") + $"/portal/workspaces/{tenant.Key}/applications");
        throughOtherTenant.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var disableTenant = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put,
            $"/api/v1/platform/tenants/{tenant.Id}", new { name = "Disabled", isActive = false });
        disableTenant.EnsureSuccessStatusCode();
        using var inactive = await visitor.GetAsync(url);
        inactive.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string Root((Guid Id, string Key) tenant, string appKey) => $"/t/{tenant.Key}/api/v1/{appKey}";

    private static async Task<(Guid Id, string Key)> CreateAsync(HttpClient client, string adminEmail, params string[] applications)
    {
        var key = "company-" + Guid.NewGuid().ToString("N");
        using var response = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, "/api/v1/platform/tenants", new { key, name = key, applications, adminEmail });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var tenant = (await ValueAsync(response)).GetProperty("tenant");
        tenant.GetProperty("applications").EnumerateArray().Should().OnlyContain(application => application.GetProperty("provisioningStatus").GetString() == "Ready");
        return (tenant.GetProperty("id").GetGuid(), key);
    }
    private static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); return document.RootElement.GetProperty("value").Clone();
    }
}
