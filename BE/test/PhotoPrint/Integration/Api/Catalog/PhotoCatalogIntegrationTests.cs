namespace OnePortal.Tests.PhotoPrint.Integration.Api.Catalog;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.PhotoPrint.Integration.Fixtures.PhotoPrintApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class PhotoCatalogIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task SeededCatalogSupportsSizeSearchAndRejectsCrossModuleRoute()
    {
        using var guest = fixture.CreateAnonymousClient();
        using var categories = await guest.GetAsync(Root + "/categories");
        categories.EnsureSuccessStatusCode();
        using var family = await ApiTestJson.ReadAsync(categories);
        Assert.Equal(7, family.RootElement.GetProperty("value").GetArrayLength());
        using var products = await guest.GetAsync(Root + "/products?search=15x10&usage=memories");
        products.EnsureSuccessStatusCode();
        using var catalog = await ApiTestJson.ReadAsync(products);
        var productsFound = catalog.RootElement.GetProperty("value").GetProperty("items");
        Assert.Single(productsFound.EnumerateArray());
        Assert.Equal("in-anh-10x15", productsFound[0].GetProperty("slug").GetString());
        using var denied = await guest.GetAsync("/t/landing-default/api/v1/landing/photoprint/products");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        using var newModule = await guest.GetAsync("/api/v1/portal/workspaces/photoprint-default/applications");
        newModule.EnsureSuccessStatusCode();
        using var workspace = await ApiTestJson.ReadAsync(newModule);
        Assert.Equal("photoprint", workspace.RootElement.GetProperty("value").GetProperty("appKeys")[0].GetString());
    }
}
