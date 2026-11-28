namespace OnePortal.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

[Collection(PostgresApiCollection.Name)]
public sealed class VirtualFitFlowIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Provisioning_SeedsCatalogStockOrdersAndBills_PerTenant()
    {
        var (root, admin) = await InstallAsync();
        using var owner = admin;
        using var guest = fixture.CreateAnonymousClient();
        var categories = await ValueAsync(await guest.GetAsync(root + "/categories"));
        Assert.Equal(5, categories.GetArrayLength());
        var catalog = await ValueAsync(await guest.GetAsync(root + "/products?pageSize=40"));
        Assert.Equal(16, catalog.GetProperty("total").GetInt32());
        Assert.Equal(61, catalog.GetProperty("items").EnumerateArray().Sum(product => product.GetProperty("variantSkus").GetArrayLength()));

        var snapshot = await ValueAsync(await admin.GetAsync(root + "/dashboard"));
        Assert.Equal(2, snapshot.GetProperty("lowStockSkus").GetInt32());
        Assert.Equal(1, snapshot.GetProperty("pendingPayments").GetInt32());
        var config = await ValueAsync(await guest.GetAsync(root + "/payments/config"));
        Assert.True(config.GetProperty("isDemo").GetBoolean());
        Assert.True(config.GetProperty("momoEnabled").GetBoolean());
        Assert.Equal("MB", config.GetProperty("bankCode").GetString());

        var receipts = await ValueAsync(await admin.GetAsync(root + "/inventory/receipts"));
        Assert.Equal("Completed", receipts.GetProperty("items")[0].GetProperty("status").GetString());
        var bill = await ValueAsync(await guest.GetAsync(root + "/bills/track?billNumber=HD-20261128-0001&phone=0900000001"));
        Assert.Equal("Paid", bill.GetProperty("paymentStatus").GetString());
        Assert.Equal(2, bill.GetProperty("details").GetArrayLength());
        Assert.Equal("MOMO-DEMO-0001", bill.GetProperty("payments")[0].GetProperty("providerTransId").GetString());

        using var denied = await guest.GetAsync(root + "/inventory/skus");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var wrongPhone = await guest.GetAsync(root + "/orders/track?orderCode=VF-20261128-0001&phone=0900000002");
        Assert.Equal(HttpStatusCode.NotFound, wrongPhone.StatusCode);
        using var wrongTenant = await guest.GetAsync("/t/landing-default/api/v1/virtualfit/categories");
        Assert.Equal(HttpStatusCode.NotFound, wrongTenant.StatusCode);
    }

    [Fact]
    public async Task ProductImages_ListAndDeleteUploadsOnlyInTheirTenantAndProduct()
    {
        var (root, owner) = await InstallAsync();
        using var admin = owner;
        using var guest = fixture.CreateAnonymousClient();
        var product = await ValueAsync(await guest.GetAsync(root + "/products/linen-shirt"));
        var productId = product.GetProperty("id").GetGuid();
        var otherProduct = await ValueAsync(await guest.GetAsync(root + "/products/basic-t-shirt"));
        var imagesPath = $"{root}/products/{productId}/images";
        using var multipart = new MultipartFormDataContent();
        var png = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/lAMAAAAASUVORK5CYII="));
        png.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        multipart.Add(png, "file", "sample.png");
        var uploaded = await ValueAsync(await admin.PostAsync(imagesPath, multipart));
        var list = await ValueAsync(await admin.GetAsync(imagesPath));
        var image = Assert.Single(list.EnumerateArray());
        Assert.Equal(uploaded.GetProperty("url").GetString(), image.GetProperty("url").GetString());
        var imageId = image.GetProperty("id").GetGuid();
        using var noAccess = await guest.GetAsync(imagesPath);
        Assert.Equal(HttpStatusCode.Unauthorized, noAccess.StatusCode);
        using var wrongProduct = await admin.DeleteAsync($"{root}/products/{otherProduct.GetProperty("id").GetGuid()}/images/{imageId}");
        Assert.Equal(HttpStatusCode.NotFound, wrongProduct.StatusCode);
        using var wrongTenant = await admin.DeleteAsync($"/t/virtualfit-default/api/v1/virtualfit/products/{productId}/images/{imageId}");
        Assert.Equal(HttpStatusCode.Forbidden, wrongTenant.StatusCode);
        using var publicImage = await guest.GetAsync($"{root}/images/{imageId}");
        Assert.Equal(HttpStatusCode.OK, publicImage.StatusCode);
        Assert.True((await ValueAsync(await admin.DeleteAsync($"{imagesPath}/{imageId}"))).GetBoolean());
        using var missing = await guest.GetAsync($"{root}/images/{imageId}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Checkout_ConcurrentStockUpdates_Idempotency_AndCancelAfterShipping()
    {
        var (root, admin) = await InstallAsync();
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

    [Fact]
    public async Task Receipts_AndVietQrVerification_UpdateStockAndIssueOneBill()
    {
        var (root, admin) = await InstallAsync();
        using var owner = admin;
        using var guest = fixture.CreateAnonymousClient();
        var sku = await SkuAsync(root, guest);
        var skuId = sku.GetProperty("id").GetGuid();
        var receipt = await ValueAsync(await admin.PostAsJsonAsync(root + "/inventory/receipts",
            new { supplierName = "Supplier test", items = new[] { new { variantSkuId = skuId, quantity = 4, unitCost = 100_000 } } }));
        Assert.Equal((3, 0, 3), await ReadStockAsync(admin, root, skuId));
        var receiptRoute = $"{root}/inventory/receipts/{receipt.GetProperty("id").GetGuid()}/complete";
        var revision = new { expectedRevision = receipt.GetProperty("revision").GetInt32() };
        await ValueAsync(await admin.PutAsJsonAsync(receiptRoute, revision));
        Assert.Equal((7, 0, 7), await ReadStockAsync(admin, root, skuId));
        using var doubleComplete = await admin.PutAsJsonAsync(receiptRoute, revision);
        Assert.Equal(HttpStatusCode.Conflict, doubleComplete.StatusCode);

        var order = await ValueAsync(await guest.PostAsJsonAsync(root + "/orders", Checkout(skuId, 1, "BankVietQr", "0910000121")));
        var orderCode = order.GetProperty("orderCode").GetString();
        var amount = order.GetProperty("grandTotal").GetDecimal();
        var memo = order.GetProperty("transferMemo").GetString();
        var confirmation = new { orderCode, bankCode = "MB", amount, transferMemo = memo, customerPhone = "0910000121" };
        using var spoofed = await guest.PostAsJsonAsync(root + "/payments/bank-confirm", new
        { confirmation.orderCode, confirmation.bankCode, amount = 1, confirmation.transferMemo, confirmation.customerPhone });
        Assert.Equal(HttpStatusCode.Conflict, spoofed.StatusCode);
        var submitted = await ValueAsync(await guest.PostAsJsonAsync(root + "/payments/bank-confirm", confirmation));
        Assert.Equal("PendingVerify", submitted.GetProperty("paymentStatus").GetString());

        var payments = await ValueAsync(await admin.GetAsync(root + "/payments?search=" + orderCode));
        var pending = payments.GetProperty("items")[0];
        var verify = $"{root}/payments/{pending.GetProperty("id").GetGuid()}/verify";
        var input = new { isVerified = true, providerTransId = "MB-TEST-001", expectedRevision = pending.GetProperty("revision").GetInt32() };
        var verified = await ValueAsync(await admin.PutAsJsonAsync(verify, input));
        Assert.Equal("Verified", verified.GetProperty("status").GetString());
        var bill = await ValueAsync(await guest.GetAsync(root + "/bills/track?orderCode=" + orderCode + "&phone=0910000121"));
        Assert.Equal(amount, bill.GetProperty("paidAmount").GetDecimal());
        var reissued = await ValueAsync(await admin.PostAsync($"{root}/bills/issue-from-order/{order.GetProperty("id").GetGuid()}", null));
        Assert.Equal(bill.GetProperty("id").GetGuid(), reissued.GetProperty("id").GetGuid());
    }

    private async Task<(string Root, HttpClient Admin)> InstallAsync()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        var admin = fixture.CreateClientFor(owner.Id, "User");
        var key = "vfit-test-" + Guid.NewGuid().ToString("N");
        using var tenant = await admin.PostAsJsonAsync("/api/v1/platform/tenants",
            new { key, name = "VirtualFit test", applications = new[] { "virtualfit" }, adminEmail = owner.Email });
        Assert.True(tenant.IsSuccessStatusCode, await tenant.Content.ReadAsStringAsync());
        return ($"/t/{key}/api/v1/virtualfit", admin);
    }

    private static async Task<JsonElement> ValueAsync(HttpResponseMessage message)
    {
        using (message)
        {
            var body = await message.Content.ReadAsStringAsync();
            Assert.True(message.IsSuccessStatusCode, $"{message.StatusCode} {body}");
            using var document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("value").Clone();
        }
    }

    private static async Task<JsonElement> SkuAsync(string root, HttpClient guest)
    {
        var product = await ValueAsync(await guest.GetAsync(root + "/products/linen-shirt"));
        return product.GetProperty("variantSkus").EnumerateArray().Single(row => row.GetProperty("skuCode").GetString() == "VF-LIN-WHT-L");
    }

    private static object Checkout(Guid skuId, int quantity, string method, string phone) =>
        new { checkoutRequestId = Guid.NewGuid(), customerName = "Khách thử", customerPhone = phone, deliveryMethod = "StorePickup",
            paymentMethod = method, items = new[] { new { variantSkuId = skuId, quantity } } };

    private static Task<JsonElement> SetStatusAsync(HttpClient admin, string root, JsonElement order, string status) =>
        SendStatusAsync(admin, $"{root}/orders/{order.GetProperty("id").GetGuid()}/status", new { status, expectedRevision = order.GetProperty("revision").GetInt32() });

    private static async Task<JsonElement> SendStatusAsync(HttpClient admin, string path, object input) =>
        await ValueAsync(await admin.PutAsJsonAsync(path, input));

    private static async Task<(int Stock, int Reserved, int Available)> ReadStockAsync(HttpClient admin, string root, Guid sku)
    {
        var inventory = await ValueAsync(await admin.GetAsync(root + "/inventory/skus?search=VF-LIN-WHT-L"));
        var row = inventory.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == sku);
        return (row.GetProperty("stockQty").GetInt32(), row.GetProperty("reservedQty").GetInt32(), row.GetProperty("availableQty").GetInt32());
    }
}
