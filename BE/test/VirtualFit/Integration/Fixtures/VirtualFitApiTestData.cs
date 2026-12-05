namespace OnePortal.Tests.VirtualFit.Integration.Fixtures;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

internal static class VirtualFitApiTestData
{
    internal static async Task<(string Root, HttpClient Admin)> InstallAsync(PostgresApiFixture fixture)
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        var admin = fixture.CreateClientFor(owner.Id, "User");
        var key = "vfit-test-" + Guid.NewGuid().ToString("N");
        using var tenant = await admin.PostAsJsonAsync("/api/v1/platform/tenants",
            new { key, name = "VirtualFit test", applications = new[] { "virtualfit" }, adminEmail = owner.Email });
        Assert.True(tenant.IsSuccessStatusCode, await tenant.Content.ReadAsStringAsync());
        return ($"/t/{key}/api/v1/virtualfit", admin);
    }

    internal static async Task<JsonElement> ValueAsync(HttpResponseMessage message)
    {
        using (message)
        {
            var body = await message.Content.ReadAsStringAsync();
            Assert.True(message.IsSuccessStatusCode, $"{message.StatusCode} {body}");
            using var document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("value").Clone();
        }
    }

    internal static async Task<JsonElement> SkuAsync(string root, HttpClient guest)
    {
        var product = await ValueAsync(await guest.GetAsync(root + "/products/linen-shirt"));
        return product.GetProperty("variantSkus").EnumerateArray().Single(row => row.GetProperty("skuCode").GetString() == "VF-LIN-WHT-L");
    }

    internal static object Checkout(Guid skuId, int quantity, string method, string phone) =>
        new { checkoutRequestId = Guid.NewGuid(), customerName = "Khách thử", customerPhone = phone, deliveryMethod = "StorePickup",
            paymentMethod = method, items = new[] { new { variantSkuId = skuId, quantity } } };

    internal static Task<JsonElement> SetStatusAsync(HttpClient admin, string root, JsonElement order, string status) =>
        SendStatusAsync(admin, $"{root}/orders/{order.GetProperty("id").GetGuid()}/status", new { status, expectedRevision = order.GetProperty("revision").GetInt32() });

    internal static async Task<JsonElement> SendStatusAsync(HttpClient admin, string path, object input) =>
        await ValueAsync(await admin.PutAsJsonAsync(path, input));

    internal static async Task<(int Stock, int Reserved, int Available)> ReadStockAsync(HttpClient admin, string root, Guid sku)
    {
        var inventory = await ValueAsync(await admin.GetAsync(root + "/inventory/skus?search=VF-LIN-WHT-L"));
        var row = inventory.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == sku);
        return (row.GetProperty("stockQty").GetInt32(), row.GetProperty("reservedQty").GetInt32(), row.GetProperty("availableQty").GetInt32());
    }
}
