namespace OnePortal.Application.Abstractions;

using System.Text.Json;
using OnePortal.Contract.Services.V1.Travel.Payments;

public interface ITravelPaymentGateway
{
    bool IsEnabled(string tenantKey, string provider);
    bool SupportsAmount(string provider, long amount);
    Task<TravelPaymentLink?> CreateAsync(string tenantKey, string provider, TravelPaymentRequest payment, CancellationToken cancellationToken);
    TravelPaymentNotice? Verify(string tenantKey, string provider, JsonElement payload);
}
