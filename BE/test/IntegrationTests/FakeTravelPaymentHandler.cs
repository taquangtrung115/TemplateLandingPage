namespace OnePortal.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal sealed class FakeTravelPaymentHandler : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Post || request.Content is null) return new(HttpStatusCode.BadRequest);
        var input = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        if (request.RequestUri?.Host == "test-payment.momo.vn" && request.RequestUri.AbsolutePath == "/v2/gateway/api/create")
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new
            {
                resultCode = 0, orderId = input.GetProperty("orderId").GetString(),
                payUrl = "https://test-payment.momo.vn/v2/gateway/pay?sample=1",
            }) };

        if (request.RequestUri?.Host != "api-merchant.payos.vn" || request.RequestUri.AbsolutePath != "/v2/payment-requests")
            return new(HttpStatusCode.BadRequest);
        var data = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["amount"] = input.GetProperty("amount").GetInt64(), ["orderCode"] = input.GetProperty("orderCode").GetInt64(),
            ["paymentLinkId"] = "123abc", ["checkoutUrl"] = "https://pay.payos.vn/web/123abc",
        };
        return new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { code = "00", data,
                signature = Sign(PostgresApiFixture.TravelTestChecksum, string.Join("&", data.Select(field => $"{field.Key}={field.Value}"))) }),
        };
    }

    internal static string Sign(string key, string message) => Convert.ToHexStringLower(
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(message)));
}
