namespace OnePortal.Tests.VirtualFit.Integration.Api.Payments;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static OnePortal.Tests.VirtualFit.Integration.Fixtures.VirtualFitApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class PaymentAndStockReceiptsIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Receipts_AndVietQrVerification_UpdateStockAndIssueOneBill()
    {
        var (root, admin) = await InstallAsync(fixture);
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

        var route = $"{root}/orders/{order.GetProperty("id").GetGuid()}/status";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(route,
            new { status = "Cancelled", expectedRevision = order.GetProperty("revision").GetInt32() + 1 })).StatusCode);
        var payments = await ValueAsync(await admin.GetAsync(root + "/payments?search=" + orderCode));
        var pending = payments.GetProperty("items")[0];
        var verify = $"{root}/payments/{pending.GetProperty("id").GetGuid()}/verify";
        var input = new { isVerified = true, providerTransId = "MB-TEST-001", expectedRevision = pending.GetProperty("revision").GetInt32() };
        var verified = await ValueAsync(await admin.PutAsJsonAsync(verify, input));
        Assert.Equal("Verified", verified.GetProperty("status").GetString());
        var bill = await ValueAsync(await guest.PostAsJsonAsync(root + "/bills/track", new { orderCode, phone = "0910000121" }));
        Assert.Equal(amount, bill.GetProperty("paidAmount").GetDecimal());
        var reissued = await ValueAsync(await admin.PostAsync($"{root}/bills/issue-from-order/{order.GetProperty("id").GetGuid()}", null));
        Assert.Equal(bill.GetProperty("id").GetGuid(), reissued.GetProperty("id").GetGuid());
        var paid = await ValueAsync(await guest.PostAsJsonAsync(root + "/orders/track", new { orderCode, phone = "0910000121" }));
        var cancelled = await SetStatusAsync(admin, root, paid, "Cancelled");
        Assert.Equal("RefundPending", cancelled.GetProperty("paymentStatus").GetString());
        var refund = new { status = "Refunded", note = "REF-TEST", expectedRevision = cancelled.GetProperty("revision").GetInt32() };
        var refunded = await SendStatusAsync(admin, route, refund);
        Assert.Equal("Refunded", refunded.GetProperty("paymentStatus").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(route, refund)).StatusCode);
        Assert.Equal((7, 0, 7), await ReadStockAsync(admin, root, skuId));
    }
}
