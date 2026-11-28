namespace OnePortal.Presentation.APIs.Restaurant;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;
using OnePortal.Contract.Services.V1.Restaurant.Stock;

public sealed class RestaurantStockApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/restaurant/admin").WithTags("Restaurant stock")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/stock-documents", async (string? kind, int? page, Guid? ingredientId, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetStockDocumentsQuery(kind, page ?? 1, ingredientId), ct), context));

        group.MapGet("/stock-documents/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetStockDocumentQuery(id), ct), context));

        group.MapPost("/stock-documents", async (PostStockInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new PostStockCommand(input), ct), context, StatusCodes.Status201Created));

        group.MapPost("/sales", async (PostSaleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new PostSaleCommand(input), ct), context, StatusCodes.Status201Created));

        group.MapPost("/sales/{id:guid}/reversal", async (Guid id, ReverseSaleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new ReverseSaleCommand(id, input), ct), context, StatusCodes.Status201Created));
    }
}
