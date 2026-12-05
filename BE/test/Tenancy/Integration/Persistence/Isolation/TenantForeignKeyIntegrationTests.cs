namespace OnePortal.Tests.Tenancy.Integration.Persistence.Isolation;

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
public sealed class TenantForeignKeyIntegrationTests(PostgresApiFixture fixture)
{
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
}
