namespace OnePortal.Presentation.APIs.Travel;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class TravelCatalogApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/travel").WithTags("Travel storefront")
            .AllowAnonymous();

        group.MapGet("/tours", async (string? search, string? region, string? mode, DateOnly? from, DateOnly? to, int? guests, int? page, int? size, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SearchToursQuery(search, region, mode, from, to, guests ?? 1, page ?? 1, size ?? 12), ct), context));

        group.MapGet("/tours/{slug}", async (string slug, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new GetTourQuery(slug), ct), context));

        group.MapGet("/departures/{id:guid}/availability", async (Guid id, int? guests, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new GetAvailabilityQuery(id, guests ?? 1), ct), context));

        group.MapGet("/settings", async (ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new GetTravelSettingsQuery(), ct), context));
    }
}
