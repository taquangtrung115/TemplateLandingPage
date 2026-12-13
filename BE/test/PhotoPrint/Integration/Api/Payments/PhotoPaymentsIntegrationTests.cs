namespace OnePortal.Tests.PhotoPrint.Integration.Api.Payments;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;

[Collection(PostgresApiCollection.Name)]
public sealed class PhotoPaymentsIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Payments_RequireAdminReconciliationAndRecordOfflineSettlement()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var key = "photo-qr-" + Guid.NewGuid().ToString("N");
        using var tenant = await admin.PostAsJsonAsync("/api/v1/platform/tenants", new { key, name = "Photo QR test", applications = new[] { "photoprint" }, adminEmail = owner.Email });
        tenant.EnsureSuccessStatusCode();
        var root = $"/t/{key}/api/v1/photoprint";
        const string account = "0000000000";
        using var bank = await admin.PutAsJsonAsync(root + "/contact-config", new
        {
            brandName = "Photo QR test", vietQrEnabled = true, bankCode = "MB", bankAccountNumber = account, bankAccountName = "PHOTO TEST",
        });
        bank.EnsureSuccessStatusCode();
        var comboGroupId = Guid.NewGuid();
        var items = new List<object>();
        foreach (var slug in new[] { "anh-the", "in-anh-10x15", "in-mau-photo-a4" })
        {
            using var response = await guest.GetAsync(root + "/products/" + slug);
            response.EnsureSuccessStatusCode();
            using var json = await ApiTestJson.ReadAsync(response);
            var product = json.RootElement.GetProperty("value");
            using var sizes = System.Text.Json.JsonDocument.Parse(product.GetProperty("printSizesJson").GetString()!);
            using var surfaces = System.Text.Json.JsonDocument.Parse(product.GetProperty("paperOrSurfaceOptionsJson").GetString()!);
            var size = sizes.RootElement[0];
            items.Add(new
            {
                productId = product.GetProperty("id").GetGuid(),
                sizeLabel = size.GetProperty("label").GetString(), widthCm = size.GetProperty("widthCm").GetDecimal(), heightCm = size.GetProperty("heightCm").GetDecimal(),
                surfaceName = surfaces.RootElement[0].GetProperty("name").GetString(),
                quantity = 1, turnaroundMode = "Standard", sendAlbumLater = true, comboGroupId, lineTotal = 1,
            });
        }
        const string phone = "0904567890";
        using var order = await guest.PostAsJsonAsync(root + "/orders", new { checkoutRequestId = Guid.NewGuid(), customerName = "Combo test", customerPhone = phone, deliveryMethod = "Pickup", paymentMethod = "VietQr", items });
        order.EnsureSuccessStatusCode();
        using var orderData = await ApiTestJson.ReadAsync(order);
        var saved = orderData.RootElement.GetProperty("value");
        var orderCode = saved.GetProperty("orderCode").GetString();
        var transferMemo = saved.GetProperty("transferMemo").GetString();
        var amount = saved.GetProperty("grandTotal").GetInt32();
        Assert.Equal(40800, amount);
        Assert.Equal(7200, saved.GetProperty("comboDiscountTotal").GetInt32());

        object Payment(int value, string customerPhone = phone) =>
            new { orderCode, customerPhone, bankCode = "MB", bankAccountNumber = account, amount = value, transferMemo, note = "Đơn test" };

        using var wrong = await guest.PostAsJsonAsync(root + "/payments/vietqr-confirm", Payment(amount - 1));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        using var otherPhone = await guest.PostAsJsonAsync(root + "/payments/vietqr-confirm", Payment(amount, "0911111111"));
        Assert.Equal(HttpStatusCode.NotFound, otherPhone.StatusCode);
        using var confirmation = await guest.PostAsJsonAsync(root + "/payments/vietqr-confirm", Payment(amount));
        confirmation.EnsureSuccessStatusCode();
        using var repeat = await guest.PostAsJsonAsync(root + "/payments/vietqr-confirm", Payment(amount));
        repeat.EnsureSuccessStatusCode();
        using var firstData = await ApiTestJson.ReadAsync(confirmation);
        using var repeatedData = await ApiTestJson.ReadAsync(repeat);
        Assert.Equal(ApiTestJson.StringValue(firstData.RootElement, "value", "transactionCode"), ApiTestJson.StringValue(repeatedData.RootElement, "value", "transactionCode"));
        using var forbidden = await guest.GetAsync(root + "/payments");
        Assert.Equal(HttpStatusCode.Unauthorized, forbidden.StatusCode);
        using var list = await admin.GetAsync(root + "/payments?status=PendingVerify&search=" + orderCode);
        list.EnsureSuccessStatusCode();
        using var ledger = await ApiTestJson.ReadAsync(list);
        var records = ledger.RootElement.GetProperty("value").GetProperty("items");
        Assert.Equal(1, records.GetArrayLength());
        var id = records[0].GetProperty("id").GetGuid();
        using var verified = await admin.PutAsJsonAsync($"{root}/payments/{id}/verify", new { status = "Verified", expectedRevision = 0 });
        verified.EnsureSuccessStatusCode();
        using var stale = await admin.PutAsJsonAsync($"{root}/payments/{id}/verify", new { status = "Rejected", expectedRevision = 0 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var track = await guest.PostAsJsonAsync(root + "/orders/track", new { code = orderCode, phone });
        using var tracking = await ApiTestJson.ReadAsync(track);
        Assert.Equal("Paid", ApiTestJson.StringValue(tracking.RootElement, "value", "paymentStatus"));

        foreach (var paymentMethod in new[] { "Cash", "Deposit" })
        {
            using var offline = await guest.PostAsJsonAsync(root + "/orders", new { checkoutRequestId = Guid.NewGuid(), customerName = "Thanh toán tại quầy", customerPhone = phone, deliveryMethod = "Pickup", paymentMethod, items });
            offline.EnsureSuccessStatusCode();
            using var offlineJson = await ApiTestJson.ReadAsync(offline);
            var offlineOrder = offlineJson.RootElement.GetProperty("value");
            var offlineCode = offlineOrder.GetProperty("orderCode").GetString();
            using var adminOrders = await admin.GetAsync($"{root}/orders?search={offlineCode}");
            adminOrders.EnsureSuccessStatusCode();
            using var adminOrdersJson = await ApiTestJson.ReadAsync(adminOrders);
            var adminOrder = Assert.Single(adminOrdersJson.RootElement.GetProperty("value").GetProperty("items").EnumerateArray());
            var path = $"{root}/orders/{adminOrder.GetProperty("id").GetGuid()}/offline-payment";
            var revision = adminOrder.GetProperty("revision").GetInt32();
            using var denied = await guest.PostAsJsonAsync(path, new { amount, expectedRevision = revision });
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            using var partial = await admin.PostAsJsonAsync(path, new { amount = amount - 1, expectedRevision = revision });
            Assert.Equal(HttpStatusCode.BadRequest, partial.StatusCode);
            using var settled = await admin.PostAsJsonAsync(path, new { amount, expectedRevision = revision, staffNote = "Đã nhận đủ" });
            Assert.Equal(HttpStatusCode.Created, settled.StatusCode);
            using var duplicate = await admin.PostAsJsonAsync(path, new { amount, expectedRevision = revision });
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            using var offlineTrack = await guest.PostAsJsonAsync(root + "/orders/track", new { code = offlineCode, phone });
            using var result = await ApiTestJson.ReadAsync(offlineTrack);
            Assert.Equal("Paid", ApiTestJson.StringValue(result.RootElement, "value", "paymentStatus"));
        }
    }
}
