namespace OnePortal.Tests.PhotoPrint.Integration.Api.Orders;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.PhotoPrint.Integration.Fixtures.PhotoPrintApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class PhotoOrdersIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task GuestUploadsOrdersAndTracks_OnlyWorkspaceAdminCanInspectCropAndManage()
    {
        using var guest = fixture.CreateAnonymousClient();
        using var orderPage = await guest.GetAsync(Root + "/products/in-anh-10x15");
        orderPage.EnsureSuccessStatusCode();
        using var product = await ApiTestJson.ReadAsync(orderPage);
        var productId = ApiTestJson.GuidValue(product.RootElement, "value", "id");
        var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aSuQAAAAASUVORK5CYII=");
        using var request = new MultipartFormDataContent();
        var file = new ByteArrayContent(image);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        request.Add(file, "file", "sample.png");
        using var upload = await guest.PostAsync(Root + "/uploads/photos?kind=print", request);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        using var uploaded = await ApiTestJson.ReadAsync(upload);
        var fileUrl = ApiTestJson.StringValue(uploaded.RootElement, "value", "fileUrl");
        using var blockedOriginal = await guest.GetAsync(Root + fileUrl["/api/v1/photoprint".Length..] + "?download=true");
        Assert.Equal(HttpStatusCode.NotFound, blockedOriginal.StatusCode);
        var previewUrl = ApiTestJson.StringValue(uploaded.RootElement, "value", "thumbnailUrl");
        using var download = await guest.GetAsync(previewUrl);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("image/png", download.Content.Headers.ContentType!.MediaType);
        Assert.Equal(image, await download.Content.ReadAsByteArrayAsync());
        var payload = new
        {
            checkoutRequestId = Guid.NewGuid(),
            customerName = "Khách thử ảnh", customerPhone = "0901234567", deliveryMethod = "Pickup", paymentMethod = "Cash",
            items = new[] { new
            {
                productId, sizeLabel = "10 × 15 cm", widthCm = 10, heightCm = 15, surfaceName = "Giấy ảnh lụa Fujicolor",
                turnaroundMode = "Standard", quantity = 2, lineTotal = 1,
                photoFiles = new[] { new { fileUrl, originalFileName = "sample.png", widthPx = 3000, heightPx = 4000,
                    computedDpi = 1, fitMode = "Fill", focalX = .3, focalY = .8, printQty = 2, note = "Cân sáng" } },
            } },
        };
        using var order = await guest.PostAsJsonAsync(Root + "/orders", payload);
        Assert.Equal(HttpStatusCode.Created, order.StatusCode);
        using var confirmed = await ApiTestJson.ReadAsync(order);
        var result = confirmed.RootElement.GetProperty("value");
        var code = result.GetProperty("orderCode").GetString();
        using var retry = await guest.PostAsJsonAsync(Root + "/orders", payload);
        using var replay = await ApiTestJson.ReadAsync(retry);
        Assert.Equal(code, ApiTestJson.StringValue(replay.RootElement, "value", "orderCode"));
        using var mismatch = await guest.PostAsJsonAsync(Root + "/orders", new { payload.checkoutRequestId,
            customerName = "Different", payload.customerPhone, payload.deliveryMethod, payload.paymentMethod, payload.items });
        Assert.Equal(HttpStatusCode.Conflict, mismatch.StatusCode);
        Assert.Equal(6000, result.GetProperty("grandTotal").GetInt32());
        Assert.Equal(2, result.GetProperty("totalPhotoCount").GetInt32());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, result.GetProperty("items")[0].GetProperty("photoFilesJson").ValueKind);

        using var track = await guest.PostAsJsonAsync(Root + "/orders/track", new { code, phone = "+84901234567" });
        track.EnsureSuccessStatusCode();
        using var wrong = await guest.PostAsJsonAsync(Root + "/orders/track", new { code, phone = "0911111111" });
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
        using var protectedList = await guest.GetAsync(Root + "/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedList.StatusCode);

        var user = await fixture.AddUserAsync("Admin");
        using var otherApp = fixture.CreateClientFor(user.Id, "Admin");
        using var forbidden = await otherApp.GetAsync(Root + "/orders");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        await fixture.WithTenantDatabaseAsync(TenantDefaults.PhotoPrintId, "photoprint", async scoped =>
        {
            scoped.TenantMemberships.Add(TenantMembership.Create(TenantDefaults.PhotoPrintId, user.Id, "photoprint", "Admin"));
            return await scoped.SaveChangesAsync();
        });
        using var admin = fixture.CreateClientFor(user.Id, "User");
        using var orders = await admin.GetAsync(Root + "/orders?search=" + code);
        orders.EnsureSuccessStatusCode();
        using var board = await ApiTestJson.ReadAsync(orders);
        var row = board.RootElement.GetProperty("value").GetProperty("items")[0];
        var orderId = row.GetProperty("id").GetGuid();
        using var pictures = System.Text.Json.JsonDocument.Parse(row.GetProperty("items")[0].GetProperty("photoFilesJson").GetString()!);
        Assert.Equal(1, pictures.RootElement[0].GetProperty("widthPx").GetInt32());
        Assert.True(pictures.RootElement[0].GetProperty("computedDpi").GetInt32() < 150);
        Assert.Equal(.3m, pictures.RootElement[0].GetProperty("focalX").GetDecimal());
        using var update = await admin.PutAsJsonAsync($"{Root}/orders/{orderId}/status", new { status = "Printing", expectedRevision = 0, adminNote = "Đang in ảnh." });
        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        using var approval = await admin.PutAsJsonAsync($"{Root}/orders/{orderId}/file-review",
            new { expectedRevision = 0, decision = "Approved", note = "Khách đã xác nhận." });
        approval.EnsureSuccessStatusCode();
        using var print = await admin.PutAsJsonAsync($"{Root}/orders/{orderId}/status", new { status = "Printing", expectedRevision = 1 });
        print.EnsureSuccessStatusCode();
        using var conflict = await admin.PutAsJsonAsync($"{Root}/orders/{orderId}/status", new { status = "Completed", expectedRevision = 0 });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var reverse = await admin.PutAsJsonAsync($"{Root}/orders/{orderId}/status", new { status = "Pending", expectedRevision = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, reverse.StatusCode);
        using var lowOrder = await guest.PostAsJsonAsync(Root + "/orders", new
        {
            checkoutRequestId = Guid.NewGuid(),
            customerName = "Khách ảnh mờ", customerPhone = "0901234567", deliveryMethod = "Pickup", paymentMethod = "Cash",
            items = new[] { new
            {
                productId, sizeLabel = "10 × 15 cm", widthCm = 10, heightCm = 15, surfaceName = "Giấy ảnh lụa Fujicolor", turnaroundMode = "Standard", quantity = 1,
                photoFiles = new[] { new { fileUrl, originalFileName = "sample.png", widthPx = 300, heightPx = 400,
                    computedDpi = 999, fitMode = "Fill", focalX = .5, focalY = .5, printQty = 1 } },
            } },
        });
        Assert.True(lowOrder.StatusCode == HttpStatusCode.Created, await lowOrder.Content.ReadAsStringAsync());
        using var lowBody = await ApiTestJson.ReadAsync(lowOrder);
        var lowCode = ApiTestJson.StringValue(lowBody.RootElement, "value", "orderCode");
        using var reviewQueue = await admin.GetAsync(Root + "/orders?quality=Review&search=" + lowCode);
        using var queuedBody = await ApiTestJson.ReadAsync(reviewQueue);
        var flagged = Assert.Single(queuedBody.RootElement.GetProperty("value").GetProperty("items").EnumerateArray());
        var lowId = flagged.GetProperty("id").GetGuid();
        var lowPath = $"{Root}/orders/{lowId}";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(lowPath + "/status",
            new { status = "Printing", expectedRevision = 0 })).StatusCode);
        (await admin.PutAsJsonAsync(lowPath + "/file-review", new { decision = "NeedsFiles", note = "Cần ảnh gốc", expectedRevision = 0 })).EnsureSuccessStatusCode();
        using var needsFiles = await guest.PostAsJsonAsync(Root + "/orders/track", new { code = lowCode, phone = "0901234567" });
        using var needsFilesBody = await ApiTestJson.ReadAsync(needsFiles);
        Assert.Equal("NeedsFiles", ApiTestJson.StringValue(needsFilesBody.RootElement, "value", "fileQualityState"));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, needsFilesBody.RootElement.GetProperty("value").GetProperty("fileQualityNote").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(lowPath + "/file-review",
            new { decision = "Approved", expectedRevision = 1 })).StatusCode);
        (await admin.PutAsJsonAsync(lowPath + "/file-review",
            new { decision = "Approved", note = "Đã nhận ảnh gốc mới ở quầy.", expectedRevision = 1 })).EnsureSuccessStatusCode();
        (await admin.PutAsJsonAsync(lowPath + "/status", new { status = "Printing", expectedRevision = 2 })).EnsureSuccessStatusCode();
    }
}
