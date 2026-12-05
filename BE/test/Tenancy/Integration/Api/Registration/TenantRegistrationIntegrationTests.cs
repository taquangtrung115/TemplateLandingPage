namespace OnePortal.Tests.Tenancy.Integration.Api.Registration;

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
public sealed class TenantRegistrationIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Signup_GrantsOnlyTheOpenLandingWorkspace_AndDisabledWorkspacesRejectRequests()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var client = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(client, owner.Email, "landing", "quoting"); using var anonymous = fixture.CreateAnonymousClient();
        var email = $"signup-{Guid.NewGuid():N}@tenant.test";
        var registration = new { email, password = "Synthetic-password-123!", fullName = "Signup User" };
        using var closed = await ApiTestJson.SendJsonAsync(anonymous, HttpMethod.Post, Root(tenant, "landing") + "/auth/register", registration);
        closed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var open = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, $"/api/v1/platform/tenants/{tenant.Id}/applications/landing", new { isEnabled = true, allowSelfRegistration = true }); open.EnsureSuccessStatusCode();
        using var registered = await ApiTestJson.SendJsonAsync(anonymous, HttpMethod.Post, Root(tenant, "landing") + "/auth/register", registration); registered.EnsureSuccessStatusCode();
        var userId = (await ValueAsync(registered)).GetGuid(); using var user = fixture.CreateClientFor(userId, "Admin");
        using var contexts = await user.GetAsync("/api/v1/auth/contexts?appKey=quoting");
        (await ValueAsync(contexts)).GetProperty("items").GetArrayLength().Should().Be(0);
        using var unavailable = await user.GetAsync(Root(tenant, "quoting") + "/products"); unavailable.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var disable = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, $"/api/v1/platform/tenants/{tenant.Id}", new { name = "Disabled", isActive = false }); disable.EnsureSuccessStatusCode();
        using var stopped = await anonymous.GetAsync(Root(tenant, "landing") + "/templates"); stopped.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task QuotingSignup_RespectsWorkspaceSetting_AndNeverGrantsAdministrator()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var admin = fixture.CreateClientFor(owner.Id, "Admin");
        var a = await CreateAsync(admin, owner.Email, "quoting", "landing"); var b = await CreateAsync(admin, owner.Email, "quoting");
        using var guest = fixture.CreateAnonymousClient();
        using var settings = await guest.GetAsync(Root(a, "quoting") + "/auth/registration"); settings.EnsureSuccessStatusCode();
        (await ValueAsync(settings)).GetProperty("settings").GetProperty("allowSelfRegistration").GetBoolean().Should().BeFalse();
        var email = $"signup-{Guid.NewGuid():N}@test.local"; var registration = new { email, fullName = "New User", password = "Synthetic-password-123!", role = "Admin", isPlatformAdmin = true };
        using var closed = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, Root(a, "quoting") + "/auth/register", registration); closed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var opened = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, Root(a, "quoting") + "/auth/registration", new { allowSelfRegistration = true }); opened.EnsureSuccessStatusCode();
        using var signup = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, Root(a, "quoting") + "/auth/register", registration); signup.EnsureSuccessStatusCode();
        var userId = (await ValueAsync(signup)).GetGuid(); using var user = fixture.CreateClientFor(userId, "Admin");
        using var me = await user.GetAsync(Root(a, "quoting") + "/auth/me"); var profile = await ValueAsync(me);
        profile.GetProperty("role").GetString().Should().Be("User"); profile.GetProperty("isPlatformAdmin").GetBoolean().Should().BeFalse();
        using var read = await user.GetAsync(Root(a, "quoting") + "/products"); read.EnsureSuccessStatusCode();
        using var members = await user.GetAsync(Root(a, "quoting") + "/members"); members.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var escalation = await ApiTestJson.SendJsonAsync(user, HttpMethod.Put, Root(a, "quoting") + "/auth/registration", new { allowSelfRegistration = false }); escalation.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var other = await user.GetAsync(Root(b, "quoting") + "/products"); other.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var landing = await user.GetAsync(Root(a, "landing") + "/auth/me"); landing.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var disabled = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, Root(a, "quoting") + "/auth/registration", new { allowSelfRegistration = false }); disabled.EnsureSuccessStatusCode();
        using var blockedAgain = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, Root(a, "quoting") + "/auth/register", new { email = "other-" + email, fullName = "Other", password = "Synthetic-password-123!" }); blockedAgain.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
