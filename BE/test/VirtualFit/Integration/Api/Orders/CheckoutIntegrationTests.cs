namespace OnePortal.Tests.VirtualFit.Integration.Api.Orders;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static OnePortal.Tests.VirtualFit.Integration.Fixtures.VirtualFitApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class CheckoutIntegrationTests(PostgresApiFixture fixture)
{
    [Theory]
    [InlineData("MoMo")]
    [InlineData("BankVietQr")]
    public async Task UnpaidPrepaidOrderCannotShip(string channel)
    {
        var (root, admin) = await InstallAsync(fixture);
        using var owner = admin;
        using var guest = fixture.CreateAnonymousClient();
        var skuId = (await SkuAsync(root, guest)).GetProperty("id").GetGuid();
        var order = await ValueAsync(await guest.PostAsJsonAsync(root + "/orders", Checkout(skuId, 1, channel, "0910000111")));
        order = await SetStatusAsync(admin, root, order, "Confirmed");
        order = await SetStatusAsync(admin, root, order, "Packing");
        var before = await ReadStockAsync(admin, root, skuId);
        using var response = await admin.PutAsJsonAsync($"{root}/orders/{order.GetProperty("id").GetGuid()}/status",
            new { status = "Shipping", expectedRevision = order.GetProperty("revision").GetInt32() });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(before, await ReadStockAsync(admin, root, skuId));
    }

    [Fact]
    public async Task Checkout_ConcurrentStockUpdates_Idempotency_AndCancelAfterShipping()
    {
        var (root, admin) = await InstallAsync(fixture);
        using var owner = admin;
        using var guest = fixture.CreateAnonymousClient();
        var sku = await SkuAsync(root, guest);
        var skuId = sku.GetProperty("id").GetGuid();
        var payloads = new[] { Checkout(skuId, 2, "Cod", "0910000111"), Checkout(skuId, 2, "Cod", "0910000112") };
        var responses = await Task.WhenAll(payloads.Select(payload => guest.PostAsJsonAsync(root + "/orders", payload)));
        var winner = Array.FindIndex(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.True(winner >= 0, string.Join(", ", responses.Select(response => response.StatusCode)));
        using var rejected = responses[1 - winner];
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        var order = await ValueAsync(responses[winner]);
        var id = order.GetProperty("id").GetGuid();
        var retried = await ValueAsync(await guest.PostAsJsonAsync(root + "/orders", payloads[winner]));
        Assert.Equal(id, retried.GetProperty("id").GetGuid());

        var stock = await ReadStockAsync(admin, root, skuId);
        Assert.Equal((3, 2, 1), stock);
        order = await SetStatusAsync(admin, root, order, "Confirmed");
        Assert.StartsWith("HD-", order.GetProperty("billNumber").GetString());
        using var stale = await admin.PutAsJsonAsync($"{root}/orders/{id}/status", new { status = "Packing", expectedRevision = 1 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        order = await SetStatusAsync(admin, root, order, "Packing");
        order = await SetStatusAsync(admin, root, order, "Shipping");
        Assert.Equal((1, 0, 1), await ReadStockAsync(admin, root, skuId));
        await SetStatusAsync(admin, root, order, "Cancelled");
        Assert.Equal((3, 0, 3), await ReadStockAsync(admin, root, skuId));
        var ledger = await ValueAsync(await admin.GetAsync(root + "/inventory/ledger?skuCode=VF-LIN-WHT-L"));
        Assert.Contains(ledger.GetProperty("items").EnumerateArray(), row => row.GetProperty("movementType").GetString() == "CustomerReturn");
    }
}
