namespace OnePortal.Presentation.APIs.Restaurant;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class RestaurantGuestApi : IEndpoint
{
    public const string WriteRatePolicy = "restaurant-guest-write";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/restaurant").WithTags("Restaurant guest")
            .AllowAnonymous();
        group.MapGet("/menu", async (ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetPublicMenuQuery(), ct), context));

        group.MapPost("/reservations", async (CreateReservationInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new CreateReservationCommand(input), ct), context, StatusCodes.Status201Created))
            .RequireRateLimiting(WriteRatePolicy);

        group.MapPost("/reservations/track", async (TrackReservationInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new TrackReservationQuery(input), ct), context))
            .RequireRateLimiting(WriteRatePolicy);
    }
}
