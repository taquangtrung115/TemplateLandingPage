namespace OnePortal.Presentation.APIs.Travel;

using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Travel.Payments;
using OnePortal.Presentation.Abstractions;

public sealed class TravelPaymentWebhookApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/travel/payments/webhooks/{provider}",
            [RequestSizeLimit(16384)] async (string provider, JsonElement payload, ISender sender, HttpContext context, CancellationToken ct) =>
            {
                var result = await sender.Send(new ReceiveTravelPaymentCommand(provider, payload), ct);
                return result.IsSuccess ? provider == "momo" ? Results.NoContent() : Results.Ok() : TravelResponse.From(result, context);
            }).WithTags("Travel payment callbacks").AllowAnonymous();
    }
}
