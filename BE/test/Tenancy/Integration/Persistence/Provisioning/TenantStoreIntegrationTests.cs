namespace OnePortal.Tests.Tenancy.Integration.Persistence.Provisioning;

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
public sealed class TenantStoreIntegrationTests(PostgresApiFixture fixture)
{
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
}
