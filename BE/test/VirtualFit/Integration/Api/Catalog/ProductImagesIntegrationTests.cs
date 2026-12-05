namespace OnePortal.Tests.VirtualFit.Integration.Api.Catalog;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static OnePortal.Tests.VirtualFit.Integration.Fixtures.VirtualFitApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class ProductImagesIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task ProductImages_ListAndDeleteUploadsOnlyInTheirTenantAndProduct()
    {
        var (root, owner) = await InstallAsync(fixture);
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
}
