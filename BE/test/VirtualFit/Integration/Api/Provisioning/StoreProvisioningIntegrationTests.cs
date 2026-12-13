namespace OnePortal.Tests.VirtualFit.Integration.Api.Provisioning;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static OnePortal.Tests.VirtualFit.Integration.Fixtures.VirtualFitApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class StoreProvisioningIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Provisioning_SeedsCatalogStockOrdersAndBills_PerTenant()
    {
        var (root, admin) = await InstallAsync(fixture);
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
        var bill = await ValueAsync(await guest.PostAsJsonAsync(root + "/bills/track", new { billNumber = "HD-20261128-0001", phone = "0900000001" }));
        Assert.Equal("Paid", bill.GetProperty("paymentStatus").GetString());
        Assert.Equal(2, bill.GetProperty("details").GetArrayLength());
        Assert.Equal("MOMO-DEMO-0001", bill.GetProperty("payments")[0].GetProperty("providerTransId").GetString());

        using var denied = await guest.GetAsync(root + "/inventory/skus");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var wrongPhone = await guest.PostAsJsonAsync(root + "/orders/track", new { orderCode = "VF-20261128-0001", phone = "0900000002" });
        Assert.Equal(HttpStatusCode.NotFound, wrongPhone.StatusCode);
        using var wrongTenant = await guest.GetAsync("/t/landing-default/api/v1/virtualfit/categories");
        Assert.Equal(HttpStatusCode.NotFound, wrongTenant.StatusCode);
    }
}
