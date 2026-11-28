namespace OnePortal.Presentation.APIs.Travel;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Payments;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class TravelBookingApi : IEndpoint
{
    public const string WriteRatePolicy = "travel-guest-write";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/travel").WithTags("Travel booking")
            .AllowAnonymous();

        group.MapPost("/bookings", async (HoldBookingInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new HoldBookingCommand(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/bookings/track", async (TravelAccess input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new TrackBookingQuery(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/bookings/cancel", async (TravelAccess input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new CancelBookingCommand(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/payments", async (TravelPaymentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new StartTravelPaymentCommand(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/support", async (TravelTicketInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new CreateTravelTicketCommand(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/support/track", async (TravelAccess input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new TrackTravelTicketQuery(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);
    }
}
