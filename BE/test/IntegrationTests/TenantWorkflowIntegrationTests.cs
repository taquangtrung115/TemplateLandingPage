namespace OnePortal.IntegrationTests;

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

[Collection(PostgresApiCollection.Name)]
public sealed class TenantWorkflowIntegrationTests(PostgresApiFixture fixture)
{
    #region Full workflows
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

    [Fact]
    public async Task Portal_OnlyListsReadyEnabledAppsForTheRequestedActiveWorkspace()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var visitor = fixture.CreateAnonymousClient();
        var tenant = await CreateAsync(admin, owner.Email, "landing", "quoting");
        var other = await CreateAsync(admin, owner.Email, "quoting");
        var url = $"/api/v1/portal/workspaces/{tenant.Key}/applications";

        using var before = await visitor.GetAsync(url);
        before.EnsureSuccessStatusCode();
        before.Headers.CacheControl!.NoStore.Should().BeTrue();
        (await ValueAsync(before)).GetProperty("appKeys").EnumerateArray().Select(app => app.GetString())
            .Should().Equal("landing", "quoting");

        using var disableApp = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put,
            $"/api/v1/platform/tenants/{tenant.Id}/applications/quoting", new { isEnabled = false, allowSelfRegistration = false });
        disableApp.EnsureSuccessStatusCode();
        using var updated = await visitor.GetAsync(url);
        updated.EnsureSuccessStatusCode();
        (await ValueAsync(updated)).GetProperty("appKeys").EnumerateArray().Select(app => app.GetString()).Should().Equal("landing");

        using var throughOtherTenant = await visitor.GetAsync(Root(other, "quoting") + $"/portal/workspaces/{tenant.Key}/applications");
        throughOtherTenant.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var disableTenant = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put,
            $"/api/v1/platform/tenants/{tenant.Id}", new { name = "Disabled", isActive = false });
        disableTenant.EnsureSuccessStatusCode();
        using var inactive = await visitor.GetAsync(url);
        inactive.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Store_ProvisionsAndDescribesANewTenant()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        await fixture.WithDatabaseAsync(async database =>
        {
            var store = new OnePortal.Persistence.Repositories.Tenancy.TenantStore(database);
            var result = await store.CreateAsync("direct-" + Guid.NewGuid().ToString("N"), "Direct tenant", ["quoting"], owner.Email, default);
            result.IsSuccess.Should().BeTrue(); result.Value.Applications.Should().ContainSingle(application => application.ProvisioningStatus == "Ready");
            return true;
        });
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
    public async Task Provisioning_IsIdempotent_PreservesEdits_AndDoesNotCopyLegacyCompanyCatalog()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var client = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(client, owner.Email, "quoting"); var root = Root(tenant, "quoting");
        using var templates = await client.GetAsync(root + "/templates"); templates.EnsureSuccessStatusCode();
        var original = (await ValueAsync(templates)).EnumerateArray().Single(); var id = original.GetProperty("id").GetGuid();
        using var edit = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, root + "/templates/" + id, new { name = "Tenant custom template", description = "Keep", isActive = false }); edit.EnsureSuccessStatusCode();
        foreach (var unused in Enumerable.Range(0, 2))
        {
            using var retry = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, $"/api/v1/platform/tenants/{tenant.Id}/applications/quoting", new { isEnabled = true, allowSelfRegistration = true }); retry.EnsureSuccessStatusCode();
        }
        using var products = await client.GetAsync(root + "/products"); (await ValueAsync(products)).GetArrayLength().Should().Be(0);
        await fixture.WithTenantDatabaseAsync(tenant.Id, "quoting", async database =>
        {
            var saved = await database.QuotationTemplates.SingleAsync(template => template.Id == id);
            saved.Name.Should().Be("Tenant custom template"); saved.IsActive.Should().BeFalse();
            (await database.TenantSeedHistory.CountAsync()).Should().Be(1);
            (await database.TenantApplications.SingleAsync()).AllowSelfRegistration.Should().BeTrue(); return true;
        });
        using var enableLanding = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, $"/api/v1/platform/tenants/{tenant.Id}/applications/landing", new { isEnabled = true, allowSelfRegistration = false }); enableLanding.EnsureSuccessStatusCode();
        using var publicTemplates = await fixture.CreateAnonymousClient().GetAsync(Root(tenant, "landing") + "/templates");
        publicTemplates.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task PersonalCatalogUpgrade_SeedsOnlyRequestedApps_AndPreservesExistingData()
    {
        var personal = Tenant.Create("personal", "Personal");
        var locked = Tenant.Create($"locked-{Guid.NewGuid():N}", "Locked workspace");
        locked.Update(locked.Name, false);
        await fixture.WithDatabaseAsync(async database =>
        {
            database.Tenants.AddRange(personal, locked);
            await database.SaveChangesAsync();
            return true;
        });
        await fixture.WithTenantDatabaseAsync(locked.Id, "landing", async database =>
        {
            var application = TenantApplication.Create(locked.Id, "landing");
            application.MarkReady(0);
            database.TenantApplications.Add(application);
            await database.SaveChangesAsync();
            return true;
        });
        await fixture.WithTenantDatabaseAsync(personal.Id, "landing", async database =>
        {
            database.TenantApplications.Add(TenantApplication.Create(personal.Id, "landing"));
            await database.SaveChangesAsync();
            await DatabaseInitializer.ProvisionAsync(database, seedSteps: [new LandingFoundationSeed()]);
            return true;
        });
        await fixture.WithTenantDatabaseAsync(personal.Id, "quoting", async database =>
        {
            database.TenantApplications.Add(TenantApplication.Create(personal.Id, "quoting"));
            var edited = QuotingProduct.Create("CB-01", "Personal edit", null, "Unit", 1, null, null);
            var removed = QuotingProduct.Create("XQ-01", "Removed", null, "Unit", 1, null, null);
            removed.Delete();
            database.QuotingProducts.AddRange(edited, removed);
            await database.SaveChangesAsync();
            await DatabaseInitializer.ProvisionAsync(database, seedSteps: [new QuotingFoundationSeed()]);
            return true;
        });

        await fixture.WithDatabaseAsync(async database =>
        {
            (await DatabaseInitializer.NeedsInitializationAsync(database)).Should().BeTrue();
            await DatabaseInitializer.InitializeTenantApplicationAsync(database, personal.Key, "landing");
            await DatabaseInitializer.InitializeTenantApplicationAsync(database, personal.Key, "landing");
            return true;
        });

        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        using var client = fixture.CreateClientFor(owner.Id, "User");
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var retry = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put,
                $"/api/v1/platform/tenants/{personal.Id}/applications/quoting", new { isEnabled = true, allowSelfRegistration = false });
            retry.EnsureSuccessStatusCode();
        }

        await fixture.WithDatabaseAsync(async database =>
        {
            (await DatabaseInitializer.NeedsInitializationAsync(database)).Should().BeFalse();
            await DatabaseInitializer.InitializeAsync(database);
            var applications = await database.TenantApplications.IgnoreQueryFilters().AsNoTracking()
                .Where(application => application.TenantId == personal.Id || application.TenantId == locked.Id).ToListAsync();
            applications.Where(application => application.TenantId == personal.Id).Should()
                .OnlyContain(application => application.SeedVersion == 2 && application.ProvisioningStatus == "Ready");
            applications.Single(application => application.TenantId == locked.Id).SeedVersion.Should().Be(0);
            return true;
        });
        await fixture.WithTenantDatabaseAsync(personal.Id, "landing", async database =>
        {
            (await database.Templates.CountAsync()).Should().BeGreaterThan(390);
            (await database.Templates.AnyAsync(template => template.Slug == "workspace-starter")).Should().BeTrue();
            (await database.Templates.AnyAsync(template => template.Slug == "elegance-blossom")).Should().BeTrue();
            (await database.NavigationMenus.CountAsync()).Should().Be(10);
            (await database.Products.CountAsync()).Should().Be(4);
            (await database.UserCustomizations.CountAsync()).Should().Be(0);
            (await database.TenantSeedHistory.CountAsync()).Should().Be(2);
            return true;
        });
        await fixture.WithTenantDatabaseAsync(personal.Id, "quoting", async database =>
        {
            (await database.QuotingProducts.CountAsync()).Should().Be(10);
            var edited = await database.QuotingProducts.SingleAsync(product => product.Code == "CB-01");
            edited.Name.Should().Be("Personal edit");
            edited.Price.Should().Be(1);
            (await database.QuotingProducts.AnyAsync(product => product.Code == "XQ-01")).Should().BeFalse();
            (await database.QuotingProductGroups.CountAsync()).Should().Be(3);
            var systemTemplate = await database.QuotationTemplates.Include(template => template.Versions)
                .SingleAsync(template => template.Code == "TPL-CHUOI-AN-VAT-V1");
            using var seller = JsonDocument.Parse(systemTemplate.Versions.Single().SellerInfoJson);
            seller.RootElement.GetProperty("companyName").GetString().Should().Be(personal.Name);
            seller.RootElement.TryGetProperty("bankAccount", out _).Should().BeFalse();
            (await database.TenantSeedHistory.CountAsync()).Should().Be(2);
            return true;
        });
    }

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
    public async Task DatabaseForeignKeys_RejectAnotherTenantsProductGroup()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var client = fixture.CreateClientFor(owner.Id, "User");
        var a = await CreateAsync(client, owner.Email, "quoting"); var b = await CreateAsync(client, owner.Email, "quoting");
        var group = QuotingProductGroup.Create("GROUP", "A", null, 0);
        await fixture.WithTenantDatabaseAsync(a.Id, "quoting", async database => { database.QuotingProductGroups.Add(group); await database.SaveChangesAsync(); return true; });
        await fixture.WithTenantDatabaseAsync(b.Id, "quoting", async database =>
        {
            var product = QuotingProduct.Create("CROSS", "Cross", null, "Unit", 1, null, null); product.AssignGroup(group); database.QuotingProducts.Add(product);
            await ((Func<Task>)(() => database.SaveChangesAsync())).Should().ThrowAsync<DbUpdateException>(); return true;
        });
    }
    [Fact]
    public async Task SeedFailure_RollsBackPartialRows_AndRetryCompletesExactlyOnce()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var client = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(client, owner.Email, "landing");
        await fixture.WithTenantDatabaseAsync(tenant.Id, "landing", async database =>
        {
            await ((Func<Task>)(() => OnePortal.Persistence.Initialization.DatabaseInitializer.ProvisionAsync(database,
                seedSteps: [new FailedTenantSeedStep()]))).Should().ThrowAsync<InvalidOperationException>();
            database.ChangeTracker.Clear();
            (await database.Categories.AnyAsync(category => category.Slug == "partial-seed")).Should().BeFalse();
            (await database.TenantSeedHistory.CountAsync()).Should().Be(1);
            (await database.TenantApplications.SingleAsync()).ProvisioningStatus.Should().Be("Failed");
            await OnePortal.Persistence.Initialization.DatabaseInitializer.ProvisionAsync(database);
            database.ChangeTracker.Clear();
            (await database.TenantApplications.SingleAsync()).ProvisioningStatus.Should().Be("Ready");
            (await database.TenantSeedHistory.CountAsync()).Should().Be(1);
            return true;
        });
    }

    [Fact]
    public async Task ConcurrentInitializationAndBootstrap_AreIdempotent_AndDoNotRegrantRevokedPrivilege()
    {
        var owner = await fixture.AddUserAsync();
        await fixture.WithDatabaseAsync(async database =>
        {
            var options = database.GetOptions();
            async Task InitializeAsync()
            {
                await using var context = new ApplicationDbContext(options);
                await OnePortal.Persistence.Initialization.DatabaseInitializer.InitializeAsync(context);
                var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(
                    new Dictionary<string, string?> { ["Tenancy:BootstrapPlatformAdminUserId"] = owner.Id.ToString() }).Build();
                await OnePortal.Persistence.Initialization.DatabaseInitializer.BootstrapAdministratorAsync(context, configuration);
            }
            await Task.WhenAll(InitializeAsync(), InitializeAsync());
            var saved = await database.Users.SingleAsync(user => user.Id == owner.Id);
            saved.IsPlatformAdmin.Should().BeTrue();
            saved.SetPlatformAdmin(false); await database.SaveChangesAsync();
            await InitializeAsync(); database.ChangeTracker.Clear();
            (await database.Users.SingleAsync(user => user.Id == owner.Id)).IsPlatformAdmin.Should().BeFalse();
            return true;
        });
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
    #endregion

    #region Registration and administration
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
    #endregion

    #region Helpers
    private static string Root((Guid Id, string Key) tenant, string appKey) => $"/t/{tenant.Key}/api/v1/{appKey}";
    private static object Product(string code, string name) => new { code, name, unit = "Unit", price = 10m, isActive = true, category = "Chung" };
    private static async Task<Guid> ProductAsync(HttpClient client, string root, string code, string name)
    {
        using var response = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, root + "/products", Product(code, name));
        response.StatusCode.Should().Be(HttpStatusCode.Created); return (await ValueAsync(response)).GetGuid();
    }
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
    #endregion
}
