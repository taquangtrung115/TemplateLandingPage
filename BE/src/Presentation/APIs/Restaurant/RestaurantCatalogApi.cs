namespace OnePortal.Presentation.APIs.Restaurant;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class RestaurantCatalogApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/restaurant/admin").WithTags("Restaurant catalog")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/catalog", async (ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetCatalogQuery(), ct), context));

        group.MapPut("/profile", async (ProfileInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveProfileCommand(input), ct), context));

        group.MapPost("/categories", async (CategoryInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveCategoryCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        group.MapPut("/categories/{id:guid}", async (Guid id, CategoryInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveCategoryCommand(id, input), ct), context));

        group.MapPost("/tables", async (TableInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveTableCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        group.MapPut("/tables/{id:guid}", async (Guid id, TableInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveTableCommand(id, input), ct), context));

        group.MapGet("/ingredients", async (ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetIngredientsQuery(), ct), context));

        group.MapGet("/sale-options", async (ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new GetSaleOptionsQuery(), ct), context));

        group.MapPost("/ingredients", async (IngredientInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveIngredientCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        group.MapPut("/ingredients/{id:guid}", async (Guid id, IngredientInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveIngredientCommand(id, input), ct), context));

        group.MapPost("/dishes", async (DishInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveDishCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        group.MapPut("/dishes/{id:guid}", async (Guid id, DishInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            RestaurantResponse.From(await sender.Send(new SaveDishCommand(id, input), ct), context));
    }
}
