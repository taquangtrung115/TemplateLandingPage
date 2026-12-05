namespace OnePortal.Tests.Tenancy.Integration.Api.Provisioning;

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
public sealed class WorkspaceProvisioningIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Provisioning_IsIdempotent_PreservesEdits_AndDoesNotCopyLegacyCompanyCatalog()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true); using var client = fixture.CreateClientFor(owner.Id, "User");
        var tenant = await CreateAsync(client, owner.Email, "quoting"); var root = Root(tenant, "quoting");
        using var templates = await client.GetAsync(root + "/templates"); templates.EnsureSuccessStatusCode();
        var original = (await ValueAsync(templates)).EnumerateArray().Single(); var id = original.GetProperty("id").GetGuid();
        var editUrl = root + "/templates/" + id;
        using var invalidEdit = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, editUrl, new { name = "  " });
        invalidEdit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var deactivate = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, editUrl, new { name = "Inactive template", isActive = false });
        deactivate.EnsureSuccessStatusCode();
        using var edit = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, editUrl, new { name = "Tenant custom template", description = "Keep" });
        edit.EnsureSuccessStatusCode();
        foreach (var unused in Enumerable.Range(0, 2))
        {
            using var retry = await ApiTestJson.SendJsonAsync(client, HttpMethod.Put, $"/api/v1/platform/tenants/{tenant.Id}/applications/quoting", new { isEnabled = true, allowSelfRegistration = true }); retry.EnsureSuccessStatusCode();
        }
        using var products = await client.GetAsync(root + "/products"); (await ValueAsync(products)).GetArrayLength().Should().Be(0);
        await fixture.WithTenantDatabaseAsync(tenant.Id, "quoting", async database =>
        {
            var saved = await database.QuotationTemplates.SingleAsync(template => template.Id == id);
            saved.Name.Should().Be("Tenant custom template"); saved.Description.Should().Be("Keep"); saved.IsActive.Should().BeFalse();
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
}
