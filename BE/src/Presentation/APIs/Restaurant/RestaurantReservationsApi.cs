namespace OnePortal.Presentation.APIs.Restaurant;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class RestaurantReservationsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/restaurant/admin").WithTags("Restaurant reservations")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/floor", async (ISender sender, HttpContext context, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return RestaurantResponse.From(await sender.Send(new GetRestaurantFloorQuery(), ct), context);
        });
        group.MapPost("/floor/walk-ins", async (SeatWalkInInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SeatWalkInCommand(input), ct), context));
        group.MapGet("/reservations", async (DateOnly? date, string? status, int? page, string? search, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetReservationsQuery(date, status, page ?? 1, search), ct), context));

        group.MapGet("/reservations/{id:guid}/available-tables", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetAvailableTablesQuery(id), ct), context));

        group.MapPut("/reservations/{id:guid}", async (Guid id, ChangeReservationInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new ChangeReservationCommand(id, input), ct), context));
    }
}
