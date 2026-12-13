namespace OnePortal.Tests.Tenancy.Integration.Api.Members;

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
public sealed class TenantMembersIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task CreateMember_CreatesIdentityAndScopedRole_AndNeverReplacesExistingCredentials()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var admin = fixture.CreateClientFor(owner.Id, "Admin");
        var tenant = await CreateAsync(admin, owner.Email, "quoting", "landing"); var email = $"created-{Guid.NewGuid():N}@test.local";
        using var created = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, Root(tenant, "quoting") + "/members", new { email, fullName = "Scoped Admin", password = "Synthetic-password-123!", role = "Admin", tenantId = Guid.NewGuid(), appKey = "landing" });
        created.StatusCode.Should().Be(HttpStatusCode.Created); var id = (await ValueAsync(created)).GetProperty("member").GetProperty("id").GetGuid();
        using var member = fixture.CreateClientFor(id, "Admin");
        using var members = await member.GetAsync(Root(tenant, "quoting") + "/members"); members.EnsureSuccessStatusCode();
        using var platform = await member.GetAsync("/api/v1/platform/tenants"); platform.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var landing = await member.GetAsync(Root(tenant, "landing") + "/auth/me"); landing.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var duplicate = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, Root(tenant, "quoting") + "/members", new { email, fullName = "Overwrite", password = "Replacement-123!", role = "User" }); duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var login = await ApiTestJson.SendJsonAsync(fixture.CreateAnonymousClient(), HttpMethod.Post, "/api/v1/auth/login", new { email, password = "Synthetic-password-123!" }); login.EnsureSuccessStatusCode();
        using var reset = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put,
            $"/api/v1/platform/tenants/{tenant.Id}/applications/quoting/members/{id}",
            new { fullName = "Scoped Admin", newPassword = "New-synthetic-password-123!" });
        reset.EnsureSuccessStatusCode();
        using var expiredSession = await member.GetAsync(Root(tenant, "quoting") + "/members");
        expiredSession.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var nextLogin = await ApiTestJson.SendJsonAsync(fixture.CreateAnonymousClient(), HttpMethod.Post, "/api/v1/auth/login",
            new { email, password = "New-synthetic-password-123!" });
        nextLogin.EnsureSuccessStatusCode();
        using var freshSession = fixture.CreateAnonymousClient();
        freshSession.DefaultRequestHeaders.Authorization = new("Bearer", (await ValueAsync(nextLogin)).GetProperty("token").GetString());
        using var active = await freshSession.GetAsync(Root(tenant, "quoting") + "/members");
        active.EnsureSuccessStatusCode();
        await fixture.WithTenantDatabaseAsync(tenant.Id, "quoting", async database => {
            var account = await database.Users.AsNoTracking().SingleAsync(user => user.Id == id); account.FullName.Should().Be("Scoped Admin"); account.Role.Should().Be("User"); account.IsPlatformAdmin.Should().BeFalse();
            (await database.TenantMemberships.CountAsync(membership => membership.UserId == id)).Should().Be(1); return true;
        });
    }

    [Fact]
    public async Task CreateMember_InvalidInputOrUnavailableApplication_DoesNotCreateOrphanAccounts()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var admin = fixture.CreateClientFor(owner.Id, "Admin"); var tenant = await CreateAsync(admin, owner.Email, "quoting");
        var email = $"orphan-{Guid.NewGuid():N}@test.local";
        using var invalid = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, Root(tenant, "quoting") + "/members", new { email, fullName = "Invalid", password = "tiny", role = "Admin" }); invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var absent = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, $"/api/v1/platform/tenants/{tenant.Id}/applications/landing/members", new { email, fullName = "Invalid", password = "Synthetic-password-123!", role = "User" }); absent.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await fixture.WithDatabaseAsync(async database => { (await database.Users.AnyAsync(user => user.Email == email)).Should().BeFalse(); return true; });
    }
}
