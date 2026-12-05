namespace OnePortal.Tests.Tenancy.Integration.Api.Access;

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
public sealed class WorkspaceAccessIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task PlatformUsers_InheritWorkspaceRolesAndCanOverrideIndividualApps()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        var person = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var user = fixture.CreateClientFor(person.Id, "User");
        var tenant = await CreateAsync(admin, owner.Email, "landing", "quoting");
        var other = await CreateAsync(admin, owner.Email, "landing");
        var platform = $"/api/v1/platform/tenants/{tenant.Id}";
        using var grant = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, platform + "/workspace-membership", new { email = person.Email, role = "Admin" });
        grant.EnsureSuccessStatusCode();
        foreach (var app in new[] { "landing", "quoting" })
        {
            using var profile = await user.GetAsync(Root(tenant, app) + "/auth/me");
            profile.EnsureSuccessStatusCode();
            using var context = await user.GetAsync(Root(tenant, app) + "/context");
            (await ValueAsync(context)).GetProperty("role").GetString().Should().Be("Admin");
        }
        using var denied = await user.GetAsync(Root(other, "landing") + "/auth/me");
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var overrideRole = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, platform + "/applications/quoting/members",
            new { email = person.Email, role = "User", isActive = false });
        overrideRole.EnsureSuccessStatusCode();
        using var blocked = await user.GetAsync(Root(tenant, "quoting") + "/auth/me");
        blocked.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var persisted = await fixture.WithDatabaseAsync(database => new OnePortal.Persistence.Repositories.Tenancy.TenantStore(database)
            .GetTenantUsersAsync(tenant.Id, person.Email, 1, 20, default));
        persisted.Value.Items.Should().ContainSingle(account => account.Id == person.Id);
        using var roster = await admin.GetAsync(platform + "/members?search=" + Uri.EscapeDataString(person.Email));
        roster.StatusCode.Should().Be(HttpStatusCode.OK, await roster.Content.ReadAsStringAsync());
        var row = (await ValueAsync(roster)).GetProperty("items").EnumerateArray().Single();
        row.GetProperty("workspaceRole").GetString().Should().Be("Admin");
        row.GetProperty("applications")[0].GetProperty("isActive").GetBoolean().Should().BeFalse();
        using var removeOverride = await admin.DeleteAsync(platform + $"/applications/quoting/members/{person.Id}");
        removeOverride.EnsureSuccessStatusCode();
        using var restored = await user.GetAsync(Root(tenant, "quoting") + "/context");
        (await ValueAsync(restored)).GetProperty("role").GetString().Should().Be("Admin");
        var auditEndpoint = "/api/v1/platform/tenants/audit?tenantKey=" + tenant.Key;
        using var hiddenAudit = await user.GetAsync(auditEndpoint);
        hiddenAudit.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var audit = await admin.GetAsync(auditEndpoint + "&action=ApplicationRoleChanged");
        var entry = Assert.Single((await ValueAsync(audit)).GetProperty("items").EnumerateArray());
        entry.GetProperty("actorUserId").GetGuid().Should().Be(owner.Id);
        entry.GetProperty("subjectUserId").GetGuid().Should().Be(person.Id);
        entry.GetProperty("newValue").GetString().Should().Contain("User");
    }

    [Fact]
    public async Task TwoCompanies_KeepProductsAndRolesIsolated_EvenWithForgedRoleAndTenantHeaders()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var client = fixture.CreateClientFor(owner.Id, "Admin");
        var a = await CreateAsync(client, owner.Email, "quoting"); var b = await CreateAsync(client, owner.Email, "quoting");
        var rootA = Root(a, "quoting"); var rootB = Root(b, "quoting");
        using var empty = await client.GetAsync(rootA + "/products"); empty.EnsureSuccessStatusCode();
        (await ValueAsync(empty)).GetArrayLength().Should().Be(0);
        var idA = await ProductAsync(client, rootA, "SHARED-CODE", "Only A");
        await ProductAsync(client, rootB, "SHARED-CODE", "Only B");
        using var cross = await client.GetAsync(rootB + "/products/" + idA); cross.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var downgrade = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put,
            $"/api/v1/platform/tenants/{b.Id}/applications/quoting/members", new { email = owner.Email, role = "User", isActive = true });
        // Add a second administrator before changing the initial administrator's role.
        downgrade.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var anotherAdmin = await fixture.AddUserAsync();
        using var grant = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put,
            $"/api/v1/platform/tenants/{b.Id}/applications/quoting/members", new { email = anotherAdmin.Email, role = "Admin", isActive = true }); grant.EnsureSuccessStatusCode();
        using var changed = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put,
            $"/api/v1/platform/tenants/{b.Id}/applications/quoting/members", new { email = owner.Email, role = "User", isActive = true }); changed.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", a.Id.ToString());
        client.DefaultRequestHeaders.Add("X-Role", "Admin");
        using var denied = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, rootB + "/products", Product("FORGED", "Denied"));
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var stillAdmin = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, rootA + "/products", Product("ALLOWED", "A admin"));
        stillAdmin.StatusCode.Should().Be(HttpStatusCode.Created);
        using var contexts = await client.GetAsync("/api/v1/auth/contexts?appKey=quoting"); contexts.EnsureSuccessStatusCode();
        var memberships = (await ValueAsync(contexts)).GetProperty("items").EnumerateArray().ToArray();
        memberships.Single(item => item.GetProperty("tenantId").GetGuid() == b.Id).GetProperty("role").GetString().Should().Be("User");
    }

    [Fact]
    public async Task OwnerAssignment_RequiresAnActiveMembershipInTheCurrentTenant()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        var foreignUser = await fixture.AddUserAsync();
        using var client = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(client, owner.Email, "landing");
        await fixture.WithTenantDatabaseAsync(tenant.Id, "landing", async database =>
        {
            var repository = new OnePortal.Persistence.Repositories.UserRepository(database);
            (await repository.GetActiveByIdAsync(foreignUser.Id)).Should().BeNull();
            (await repository.GetActiveByIdAsync(owner.Id)).Should().NotBeNull();
            return true;
        });
    }

    [Fact]
    public async Task UploadedImage_IsStoredAndResolvedOnlyInsideItsOwningWorkspace()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var client = fixture.CreateClientFor(owner.Id, "User");
        var a = await CreateAsync(client, owner.Email, "quoting");
        var b = await CreateAsync(client, owner.Email, "quoting");
        using var bitmap = new SkiaSharp.SKBitmap(4, 4);
        bitmap.Erase(SkiaSharp.SKColors.Blue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        using var content = new MultipartFormDataContent();
        using var file = new ByteArrayContent(data.ToArray());
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "sample.png");
        using var upload = await client.PostAsync(Root(a, "quoting") + "/products/images", content);
        upload.StatusCode.Should().Be(HttpStatusCode.Created);
        var address = (await ValueAsync(upload)).GetProperty("image").GetProperty("imageUrl").GetString()!;
        address.Should().StartWith(Root(a, "quoting") + "/product-images/uploads/");
        using var anonymous = fixture.CreateAnonymousClient();
        using var own = await anonymous.GetAsync(address); own.StatusCode.Should().Be(HttpStatusCode.OK);
        using var foreign = await anonymous.GetAsync(address.Replace(a.Key, b.Key)); foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
