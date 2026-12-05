namespace OnePortal.Tests.Restaurant.Integration.Api.Stock;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Domain.Entities.Restaurant;
using OnePortal.Persistence.Repositories.Restaurant;
using Xunit;
using static OnePortal.Tests.Restaurant.Integration.Fixtures.RestaurantApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class SalesAndStockIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Sale_ReplaysOnceAndCanReverseOriginalAmountsAfterRecipeChanges()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        var root = await CreateWorkspaceAsync(admin, owner.Email);
        var catalog = await GetAsync(admin, root + "/admin/catalog");
        var ingredient = catalog.GetProperty("ingredients").EnumerateArray().Single(row => row.GetProperty("code").GetString() == "BIA");
        var ingredientId = ingredient.GetProperty("id").GetGuid();
        var dish = catalog.GetProperty("dishes").EnumerateArray().Single(row => row.GetProperty("name").GetString() == "Bia lager");
        var dishId = dish.GetProperty("id").GetGuid();

        await SendAsync(admin, HttpMethod.Post, root + "/admin/stock-documents",
            new { requestId = Guid.NewGuid(), kind = "Count", lines = new[] { new { ingredientId, quantity = 2 } } });
        using var tooLarge = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, root + "/admin/stock-documents",
            new { requestId = Guid.NewGuid(), kind = "Issue", lines = new[] { new { ingredientId, quantity = 3 } } });
        tooLarge.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var sale = new { requestId = Guid.NewGuid(), lines = new[] { new { menuItemId = dishId, quantity = 2 } } };
        var create = await Task.WhenAll(
            SendAsync(admin, HttpMethod.Post, root + "/admin/sales", sale),
            SendAsync(admin, HttpMethod.Post, root + "/admin/sales", sale));
        create[0].GetGuid().Should().Be(create[1].GetGuid());
        using var changedReplay = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, root + "/admin/sales",
            new { sale.requestId, lines = new[] { new { menuItemId = dishId, quantity = 1 } } });
        changedReplay.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var posted = await GetAsync(admin, root + "/admin/stock-documents/" + create[0].GetGuid());
        posted.GetProperty("stockLines")[0].GetProperty("delta").GetDecimal().Should().Be(-2);
        posted.GetProperty("stockLines")[0].GetProperty("balanceAfter").GetDecimal().Should().Be(0);

        await SendAsync(admin, HttpMethod.Put, root + "/admin/dishes/" + dishId, new
        {
            categoryId = dish.GetProperty("categoryId").GetGuid(), name = "Bia lager", price = 39000, isActive = true,
            recipe = new[] { new { ingredientId, quantity = 3 } }
        });
        var reversal = await SendAsync(admin, HttpMethod.Post, root + $"/admin/sales/{create[0].GetGuid()}/reversal",
            new { requestId = Guid.NewGuid(), note = "Nhập nhầm số phần" });
        var credited = await GetAsync(admin, root + "/admin/stock-documents/" + reversal.GetGuid());
        credited.GetProperty("stockLines")[0].GetProperty("delta").GetDecimal().Should().Be(2);
        credited.GetProperty("stockLines")[0].GetProperty("balanceAfter").GetDecimal().Should().Be(2);
        credited.GetProperty("document").GetProperty("total").GetInt64().Should().Be(-64000);
        using var secondReversal = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Post, root + $"/admin/sales/{create[0].GetGuid()}/reversal",
            new { requestId = Guid.NewGuid(), note = "Hủy trùng" });
        secondReversal.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var all = await GetAsync(admin, root + "/admin/stock-documents?ingredientId=" + ingredientId);
        all.GetProperty("items").GetArrayLength().Should().BeGreaterThan(2);
    }
}
