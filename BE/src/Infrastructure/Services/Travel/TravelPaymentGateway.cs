namespace OnePortal.Infrastructure.Services.Travel;

using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Services.V1.Travel.Payments;

public sealed class TravelPaymentGateway(HttpClient http, IConfiguration configuration, ILogger<TravelPaymentGateway> logger) : ITravelPaymentGateway
{
    private static readonly JsonSerializerOptions CanonicalJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly string[] MoMoNoticeFields =
        ["amount", "extraData", "message", "orderId", "orderInfo", "orderType", "partnerCode", "payType", "requestId", "responseTime", "resultCode", "transId"];

    public bool IsEnabled(string tenantKey, string provider) => Merchant(tenantKey, provider) is not null;
    public bool SupportsAmount(string provider, long amount) => provider switch
    {
        "momo" => amount is >= 1_000 and <= 50_000_000,
        "payos" => amount > 0,
        _ => false,
    };

    public async Task<TravelPaymentLink?> CreateAsync(string tenantKey, string provider, TravelPaymentRequest payment, CancellationToken ct)
    {
        var merchant = Merchant(tenantKey, provider);
        if (merchant is null || !SupportsAmount(provider, payment.Amount)) return null;
        var returnUrl = $"{merchant.Frontend}/t/{tenantKey}/booking?code={Uri.EscapeDataString(payment.BookingCode)}";
        try
        {
            return provider == "momo"
                ? await CreateMomoAsync(merchant, tenantKey, payment, returnUrl, ct)
                : await CreatePayOsAsync(merchant, payment, returnUrl, ct);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Travel {Provider} payment initialization failed for order {OrderNumber} ({ErrorType}).",
                provider, payment.OrderNumber, error.GetType().Name);
            return null;
        }
    }

    public TravelPaymentNotice? Verify(string tenantKey, string provider, JsonElement payload)
    {
        var merchant = Merchant(tenantKey, provider);
        if (merchant is null || payload.ValueKind != JsonValueKind.Object) return null;
        var signature = Text(payload, "signature");
        if (provider == "momo")
        {
            if (Text(payload, "partnerCode") != merchant.ClientId || Text(payload, "orderType") != "momo_wallet") return null;
            var signed = $"accessKey={merchant.ApiKey}&" + string.Join("&", MoMoNoticeFields.Select(key => $"{key}={Text(payload, key)}"));
            var order = Text(payload, "orderId");
            if (!Matches(merchant.Secret, signed, signature) || !order.StartsWith("kt-", StringComparison.Ordinal) ||
                !long.TryParse(order.AsSpan(3), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
                Text(payload, "requestId") != order) return null;
            if (Text(payload, "resultCode") != "0") return new(number, 0, "", null);
            var reference = Text(payload, "transId");
            return long.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var transaction) && transaction > 0 &&
                Amount(payload, out var amount) ? new(number, amount, reference, null) : null;
        }
        if (!payload.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object ||
            !Matches(merchant.Secret, Canonical(data), signature) || Text(data, "currency") != "VND" ||
            !long.TryParse(Text(data, "orderCode"), NumberStyles.None, CultureInfo.InvariantCulture, out var orderNumber) ||
            Text(data, "code") != "00") return null;
        // payOS registers the webhook using a signed sample transaction.
        if (orderNumber < 100000) return new(0, 0, "", null);
        var paymentReference = Text(data, "reference");
        var linkId = Text(data, "paymentLinkId");
        return Amount(data, out var paid) && paymentReference.Length is > 0 and <= 150 && linkId.Length is > 0 and <= 100
            ? new(orderNumber, paid, paymentReference, linkId) : null;
    }

    private async Task<TravelPaymentLink?> CreateMomoAsync(MerchantConfiguration merchant, string tenantKey, TravelPaymentRequest payment, string returnUrl, CancellationToken ct)
    {
        var orderId = "kt-" + payment.OrderNumber.ToString(CultureInfo.InvariantCulture);
        var ipnUrl = $"{merchant.Gateway}/t/{tenantKey}/api/v1/travel/payments/webhooks/momo";
        var orderInfo = "Krung Travel " + payment.BookingCode;
        const string requestType = "captureWallet";
        var signed = FormattableString.Invariant($"accessKey={merchant.ApiKey}&amount={payment.Amount}&extraData=&ipnUrl={ipnUrl}&orderId={orderId}&orderInfo={orderInfo}&partnerCode={merchant.ClientId}&redirectUrl={returnUrl}&requestId={orderId}&requestType={requestType}");
        var host = merchant.Sandbox ? "https://test-payment.momo.vn" : "https://payment.momo.vn";
        using var response = await http.PostAsJsonAsync(host + "/v2/gateway/api/create", new
        {
            partnerCode = merchant.ClientId, requestId = orderId, amount = payment.Amount, orderId, orderInfo, redirectUrl = returnUrl,
            ipnUrl, requestType, extraData = "", lang = "vi", autoCapture = true, signature = Sign(merchant.Secret, signed),
        }, ct);
        if (!response.IsSuccessStatusCode) return null;
        var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var url = Text(result, "payUrl");
        return Text(result, "resultCode") == "0" && Text(result, "orderId") == orderId && SafeCheckout(url, "momo.vn")
            ? new TravelPaymentLink(url, null) : null;
    }

    private async Task<TravelPaymentLink?> CreatePayOsAsync(MerchantConfiguration merchant, TravelPaymentRequest payment, string returnUrl, CancellationToken ct)
    {
        const string description = "KRUNGTOUR";
        var signed = FormattableString.Invariant($"amount={payment.Amount}&cancelUrl={returnUrl}&description={description}&orderCode={payment.OrderNumber}&returnUrl={returnUrl}");
        const string endpoint = "https://api-merchant.payos.vn/v2/payment-requests";
        using var request = PayOsRequest(HttpMethod.Post, endpoint, merchant);
        request.Content = JsonContent.Create(new
        {
            amount = payment.Amount, cancelUrl = returnUrl, description, orderCode = payment.OrderNumber, returnUrl,
            expiredAt = new DateTimeOffset(payment.ExpiresAtUtc).ToUnixTimeSeconds(), signature = Sign(merchant.Secret, signed),
        });
        using var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            if (TryPayOsResult(result, merchant, payment, out var data))
            {
                var id = Text(data, "paymentLinkId");
                var url = Text(data, "checkoutUrl");
                if (ValidPayOsId(id) && SafeCheckout(url, "payos.vn")) return new TravelPaymentLink(url, id);
            }
        }
        // The first request may have committed remotely before the checkout link reached OnePortal.
        using var lookup = PayOsRequest(HttpMethod.Get, endpoint + "/" + payment.OrderNumber.ToString(CultureInfo.InvariantCulture), merchant);
        using var lookupResponse = await http.SendAsync(lookup, ct);
        if (!lookupResponse.IsSuccessStatusCode) return null;
        var existing = await lookupResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        if (!TryPayOsResult(existing, merchant, payment, out var stored) || Text(stored, "status") != "PENDING") return null;
        var linkId = Text(stored, "id");
        return ValidPayOsId(linkId) ? new TravelPaymentLink("https://pay.payos.vn/web/" + linkId, linkId) : null;
    }

    private static HttpRequestMessage PayOsRequest(HttpMethod method, string url, MerchantConfiguration merchant)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("x-client-id", merchant.ClientId);
        request.Headers.Add("x-api-key", merchant.ApiKey);
        return request;
    }

    private static bool TryPayOsResult(JsonElement result, MerchantConfiguration merchant, TravelPaymentRequest payment, out JsonElement data)
    {
        data = default;
        return Text(result, "code") == "00" && result.TryGetProperty("data", out data) && data.ValueKind == JsonValueKind.Object &&
            Matches(merchant.Secret, Canonical(data), Text(result, "signature")) &&
            Text(data, "orderCode") == payment.OrderNumber.ToString(CultureInfo.InvariantCulture) && Amount(data, out var amount) && amount == payment.Amount;
    }

    private MerchantConfiguration? Merchant(string key, string provider)
    {
        if (key.Length == 0 || provider is not ("momo" or "payos")) return null;
        var settings = configuration.GetSection("Travel:Merchants:" + key);
        var credentials = settings.GetSection(provider);
        var clientId = credentials[provider == "momo" ? "PartnerCode" : "ClientId"];
        var apiKey = credentials[provider == "momo" ? "AccessKey" : "ApiKey"];
        var secret = credentials[provider == "momo" ? "SecretKey" : "ChecksumKey"];
        var frontend = Origin(settings["FrontendOrigin"]);
        var gateway = Origin(settings["GatewayOrigin"]);
        return string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(secret) ||
            frontend is null || gateway is null ? null : new(clientId, apiKey, secret, frontend, gateway, credentials.GetValue("Sandbox", true));
    }

    private static string? Origin(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var url) &&
        (url.Scheme == "https" || url.IsLoopback && url.Scheme == "http") && url.AbsolutePath == "/" &&
        string.IsNullOrEmpty(url.Query + url.Fragment + url.UserInfo) ? url.GetLeftPart(UriPartial.Authority) : null;

    private static bool SafeCheckout(string value, string domain) => Uri.TryCreate(value, UriKind.Absolute, out var url) &&
        url.Scheme == "https" && url.IsDefaultPort && string.IsNullOrEmpty(url.UserInfo) &&
        (url.Host == domain || url.Host.EndsWith("." + domain, StringComparison.Ordinal));

    private static bool ValidPayOsId(string value) => value.Length is > 0 and <= 100 && value.All(char.IsAsciiHexDigit);
    private static string Text(JsonElement value, string key) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var field)
        ? field.ValueKind == JsonValueKind.String ? field.GetString() ?? "" : field.ValueKind == JsonValueKind.Number ? field.GetRawText() : "" : "";
    private static bool Amount(JsonElement value, out long amount) =>
        long.TryParse(Text(value, "amount"), NumberStyles.None, CultureInfo.InvariantCulture, out amount) && amount is > 0 and <= 10_000_000_000;
    private static string Sign(string key, string text) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(text)));
    private static bool Matches(string key, string text, string signature) => signature.Length == 64 && signature.All(char.IsAsciiHexDigit) &&
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Sign(key, text)), Convert.FromHexString(signature));
    private static string Canonical(JsonElement data) => string.Join("&", data.EnumerateObject().OrderBy(item => item.Name, StringComparer.Ordinal)
        .Select(item => item.Name + "=" + CanonicalValue(item.Value)));
    private static string CanonicalValue(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => "",
        JsonValueKind.String => value.GetString() is "null" or "undefined" ? "" : value.GetString() ?? "",
        JsonValueKind.Array => JsonSerializer.Serialize(value.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.Object
            ? (object)item.EnumerateObject().OrderBy(field => field.Name, StringComparer.Ordinal).ToDictionary(field => field.Name, field => field.Value)
            : item), CanonicalJson),
        JsonValueKind.Object => "[object Object]",
        _ => value.GetRawText(),
    };

    private sealed record MerchantConfiguration(string ClientId, string ApiKey, string Secret, string Frontend, string Gateway, bool Sandbox);
}
