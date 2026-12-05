namespace OnePortal.Tests.PhotoPrint.Integration.Api.Support;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.PhotoPrint.Integration.Fixtures.PhotoPrintApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class PhotoSupportIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task SupportTracksByPhoneOrEmailAndRejectsNonPhotoBytes()
    {
        using var guest = fixture.CreateAnonymousClient();
        using var bad = new MultipartFormDataContent();
        bad.Add(new StringContent("<svg xmlns=\"http://www.w3.org/2000/svg\" />"), "file", "not-an-image.png");
        using var denied = await guest.PostAsync(Root + "/uploads/photos", bad);
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
        using var response = await guest.PostAsJsonAsync(Root + "/support-requests", new
        {
            fullName = "Khách hỏi in ảnh", phone = "0903405070", email = "photo@example.test",
            topic = "Kiểm tra độ nét / DPI file", priority = "normal", message = "Nhờ kiểm tra ảnh.",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var data = await ApiTestJson.ReadAsync(response);
        var code = ApiTestJson.StringValue(data.RootElement, "value", "ticketCode");
        using var result = await guest.GetAsync(Root + "/support-requests/track?code=" + code + "&contact=photo%40example.test");
        result.EnsureSuccessStatusCode();
        using var ticket = await ApiTestJson.ReadAsync(result);
        Assert.Equal("New", ApiTestJson.StringValue(ticket.RootElement, "value", "status"));
    }
}
