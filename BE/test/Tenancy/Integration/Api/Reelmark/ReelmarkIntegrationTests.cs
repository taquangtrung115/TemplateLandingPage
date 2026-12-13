namespace OnePortal.Tests.Tenancy.Integration.Api.Reelmark;

using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Testing.Fixtures;
using Xunit;
using static OnePortal.Tests.Tenancy.Integration.Fixtures.TenantApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class ReelmarkIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task PublicCatalogAndInquiryOnlyUseQuotingProductsFromTheSameWorkspace()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var first = await CreateAsync(admin, owner.Email, "reelmark", "quoting");
        var second = await CreateAsync(admin, owner.Email, "reelmark", "quoting");
        var firstRoot = Root(first, "reelmark");
        var secondRoot = Root(second, "reelmark");
        var apple = await AddQuotingProductAsync(first.Id, "QA-A", "Sản phẩm workspace A", true);
        var banana = await AddQuotingProductAsync(second.Id, "QA-A", "Sản phẩm workspace B", true);
        await AddQuotingProductAsync(first.Id, "QA-HIDDEN", "Sản phẩm ẩn", false);

        using var catalogResponse = await guest.GetAsync(firstRoot + "/products");
        catalogResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await ValueAsync(catalogResponse)).GetProperty("items").EnumerateArray().Should().ContainSingle().Which;
        product.GetProperty("id").GetGuid().Should().Be(apple);
        product.GetProperty("imageUrl").GetString().Should().Be("https://example.test/qa-a.png");
        product.TryGetProperty("price", out _).Should().BeFalse();
        using var invalidRoute = await guest.GetAsync("/api/v1/reelmark/products");
        invalidRoute.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var requestId = Guid.NewGuid();
        object Payload(Guid productId) => new { requestId, name = "Khách kiểm thử", email = "test@example.test",
            need = "products", productId, message = "Tư vấn sản phẩm" };
        using var outsideProduct = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, firstRoot + "/inquiries", Payload(banana));
        outsideProduct.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var created = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, firstRoot + "/inquiries", Payload(apple));
        using var repeated = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, firstRoot + "/inquiries", Payload(apple));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        repeated.StatusCode.Should().Be(HttpStatusCode.Created);
        (await ValueAsync(created)).GetProperty("id").GetGuid().Should().Be((await ValueAsync(repeated)).GetProperty("id").GetGuid());
        using var unauthorized = await guest.GetAsync(firstRoot + "/admin/inquiries");
        unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var firstInbox = await admin.GetAsync(firstRoot + "/admin/inquiries");
        firstInbox.StatusCode.Should().Be(HttpStatusCode.OK);
        var stored = (await ValueAsync(firstInbox)).GetProperty("items").EnumerateArray().Should().ContainSingle().Which;
        stored.GetProperty("productName").GetString().Should().Be("Sản phẩm workspace A");
        var inquiryRoute = firstRoot + "/admin/inquiries/" + stored.GetProperty("id").GetGuid();
        var claim = new { status = "InProgress", expectedRevision = 0 };
        using var claimed = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, inquiryRoute, claim);
        claimed.EnsureSuccessStatusCode();
        using var stale = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, inquiryRoute, claim);
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var filtered = await admin.GetAsync(firstRoot + "/admin/inquiries?status=InProgress");
        (await ValueAsync(filtered)).GetProperty("items")[0].GetProperty("isMine").GetBoolean().Should().BeTrue();
        using var closed = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, inquiryRoute, new { status = "Closed", expectedRevision = 1 });
        closed.EnsureSuccessStatusCode();
        var franchiseRequest = new { requestId = Guid.NewGuid(), name = "Khách nhượng quyền", email = "franchise@example.test", need = "franchise" };
        using var franchise = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, firstRoot + "/inquiries", franchiseRequest);
        franchise.StatusCode.Should().Be(HttpStatusCode.Created);
        var franchiseId = (await ValueAsync(franchise)).GetProperty("id").GetGuid();
        using var franchiseInbox = await admin.GetAsync(firstRoot + "/admin/inquiries");
        var storedFranchise = (await ValueAsync(franchiseInbox)).GetProperty("items").EnumerateArray()
            .Should().ContainSingle(item => item.GetProperty("id").GetGuid() == franchiseId).Which;
        storedFranchise.GetProperty("need").GetString().Should().Be("franchise");
        storedFranchise.GetProperty("productId").ValueKind.Should().Be(JsonValueKind.Null);
        using var secondInbox = await admin.GetAsync(secondRoot + "/admin/inquiries");
        secondInbox.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ValueAsync(secondInbox)).GetProperty("items").GetArrayLength().Should().Be(0);

        using var disable = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, $"/api/v1/platform/tenants/{first.Id}/applications/quoting",
            new { isEnabled = false, allowSelfRegistration = false });
        disable.StatusCode.Should().Be(HttpStatusCode.OK);
        using var disabledCatalog = await guest.GetAsync(firstRoot + "/products");
        (await ValueAsync(disabledCatalog)).GetProperty("items").GetArrayLength().Should().Be(0);
        var enabledRls = await fixture.WithTenantDatabaseAsync(first.Id, "reelmark", database => database.Database.SqlQueryRaw<bool>(
            "SELECT rowsecurity AS \"Value\" FROM pg_tables WHERE schemaname = 'reelmark' AND tablename = 'Inquiries'").SingleAsync());
        enabledRls.Should().BeTrue();
    }

    private Task<Guid> AddQuotingProductAsync(Guid tenantId, string code, string name, bool active) =>
        fixture.WithTenantDatabaseAsync(tenantId, "quoting", async database =>
        {
            var product = QuotingProduct.Create(code, name, "Mô tả dùng kiểm thử", "Gói", 12345m,
                "https://example.test/" + code.ToLowerInvariant() + ".png", "Nhóm mẫu", active);
            database.QuotingProducts.Add(product);
            await database.SaveChangesAsync();
            return product.Id;
        });

    [Fact]
    public async Task ContentSeedsAllOriginalEntriesAndCustomImagesOverrideOnlyInTheirWorkspace()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var first = await CreateAsync(admin, owner.Email, "reelmark", "quoting");
        var second = await CreateAsync(admin, owner.Email, "reelmark", "quoting");
        var firstRoot = Root(first, "reelmark");
        var secondRoot = Root(second, "reelmark");
        var firstProduct = await AddQuotingProductAsync(first.Id, "QA-IMAGE", "Có ảnh Quoting", true);
        var secondProduct = await AddQuotingProductAsync(second.Id, "QA-IMAGE", "Ảnh workspace khác", true);

        async Task<JsonElement> GetAsync(string url)
        {
            using var result = await guest.GetAsync(url);
            result.EnsureSuccessStatusCode();
            return await ValueAsync(result);
        }
        var content = await GetAsync(firstRoot + "/content");
        content.GetProperty("contactChannels").GetProperty("zaloUrl").ValueKind.Should().Be(JsonValueKind.Null);
        content.GetProperty("contactChannels").GetProperty("zaloQrImageUrl").ValueKind.Should().Be(JsonValueKind.Null);
        content.GetProperty("contactChannels").GetProperty("facebookUrl").ValueKind.Should().Be(JsonValueKind.Null);
        var recipes = content.GetProperty("recipes").EnumerateArray().ToArray();
        recipes.Select(row => row.GetProperty("slug").GetString()).Should().Equal("air-fryer-fish-balls", "spring-roll-family-story", "beef-ball-meal-ideas");
        recipes.Should().OnlyContain(row => row.GetProperty("content").GetArrayLength() > 0 && row.GetProperty("products").GetArrayLength() > 0);
        var partners = content.GetProperty("partners").EnumerateArray().ToArray();
        partners.Select(row => row.GetProperty("key").GetString()).Should().Equal("distribution", "market-development", "chain-operations");
        partners.Should().OnlyContain(row => row.GetProperty("items").GetArrayLength() > 0 && row.GetProperty("titleLines").GetArrayLength() > 0);
        var original = (await GetAsync(firstRoot + "/products")).GetProperty("items")[0];
        original.GetProperty("usesCustomImage").GetBoolean().Should().BeFalse();
        original.GetProperty("imageUrl").GetString().Should().Be("https://example.test/qa-image.png");

        var changed = recipes.Select((row, index) => index == 0
            ? new { slug = row.GetProperty("slug").GetString(), title = "Bài viết mới", category = row.GetProperty("category").GetString(),
                description = row.GetProperty("description").GetString(), hero = row.GetProperty("hero").GetString(),
                content = row.GetProperty("content"), products = row.GetProperty("products") } : (object)row).ToArray();
        object Payload(int revision, Dictionary<Guid, string> images, object? contactChannels = null) =>
            new { expectedRevision = revision, recipes = changed, partners, productImages = images, contactChannels };
        const string zaloQr = "https://example.test/zalo-qr.png";
        const string zalo = "https://zalo.me/tvs-qa";
        const string facebook = "https://www.facebook.com/tvs-qa";
        var channels = new { zaloUrl = zalo, zaloQrImageUrl = zaloQr, facebookUrl = facebook };
        using var anonymous = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Put, firstRoot + "/admin/content", Payload(1, [], channels));
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var invalidLinks = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", Payload(1, [],
            new { zaloUrl = "https://zalo.me.example.test/tvs", zaloQrImageUrl = "http://example.test/qr.png", facebookUrl = "https://www.facebook.com.example.test/tvs" }));
        invalidLinks.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var invalidLinksBody = await ApiTestJson.ReadAsync(invalidLinks);
        var validationErrors = invalidLinksBody.RootElement.GetProperty("errors").EnumerateArray();
        validationErrors.Select(error => error.GetProperty("message").GetString()).Should().BeEquivalentTo(
            ["Liên kết Zalo cần URL HTTPS của Zalo.", "Ảnh QR Zalo cần URL ảnh HTTPS hợp lệ.", "Trang Facebook cần URL HTTPS của Facebook."]);
        using var outside = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", Payload(1, new() { [secondProduct] = "https://example.test/override.png" }));
        outside.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var update = Payload(1, new() { [firstProduct] = "https://example.test/override.png" }, channels);
        using var saved = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", update);
        saved.StatusCode.Should().Be(HttpStatusCode.OK, await saved.Content.ReadAsStringAsync());
        using var stale = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", update);
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var publicContent = await GetAsync(firstRoot + "/content");
        publicContent.GetProperty("recipes")[0].GetProperty("title").GetString().Should().Be("Bài viết mới");
        publicContent.GetProperty("contactChannels").GetProperty("zaloUrl").GetString().Should().Be(zalo);
        publicContent.GetProperty("contactChannels").GetProperty("zaloQrImageUrl").GetString().Should().Be(zaloQr);
        publicContent.GetProperty("contactChannels").GetProperty("facebookUrl").GetString().Should().Be(facebook);
        var otherContent = await GetAsync(secondRoot + "/content");
        otherContent.GetProperty("recipes")[0].GetProperty("title").GetString().Should().Be(recipes[0].GetProperty("title").GetString());
        otherContent.GetProperty("contactChannels").GetProperty("zaloQrImageUrl").ValueKind.Should().Be(JsonValueKind.Null);
        (await GetAsync(firstRoot + "/products")).GetProperty("items")[0].GetProperty("imageUrl").GetString().Should().Be("https://example.test/override.png");
        using var inherit = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", Payload(2, []));
        inherit.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ValueAsync(inherit)).GetProperty("contactChannels").GetProperty("facebookUrl").GetString().Should().Be(facebook);
        (await GetAsync(firstRoot + "/products")).GetProperty("items")[0].GetProperty("imageUrl").GetString().Should().Be("https://example.test/qa-image.png");
        using var clear = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, firstRoot + "/admin/content", Payload(3, [], new { facebookUrl = " " }));
        clear.StatusCode.Should().Be(HttpStatusCode.OK);
        var clearedChannels = (await GetAsync(firstRoot + "/content")).GetProperty("contactChannels");
        clearedChannels.GetProperty("facebookUrl").ValueKind.Should().Be(JsonValueKind.Null);
        clearedChannels.GetProperty("zaloQrImageUrl").ValueKind.Should().Be(JsonValueKind.Null);
        clearedChannels.GetProperty("zaloUrl").ValueKind.Should().Be(JsonValueKind.Null);
    }
}
