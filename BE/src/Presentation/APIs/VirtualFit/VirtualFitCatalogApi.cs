namespace OnePortal.Presentation.APIs.VirtualFit;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class VirtualFitCatalogApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/virtualfit").WithTags("VirtualFit");
        group.MapGet("/categories", async (bool? includeInactive, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetCategoriesQuery(includeInactive == true), ct), context))
            .AllowAnonymous();

        group.MapGet("/products", async (string? categorySlug, string? search, bool? inStockOnly, string? sort, int? page, int? pageSize, string? size, decimal? minPrice, decimal? maxPrice, bool? includeInactive, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetProductsQuery(new(categorySlug, search, inStockOnly == true, sort, page ?? 1, pageSize ?? 24, size, minPrice, maxPrice, includeInactive == true)), ct), context))
            .AllowAnonymous();

        group.MapGet("/products/{slug}", async (string slug, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetProductQuery(slug), ct), context))
            .AllowAnonymous();

        group.MapPost("/categories", async (VfitCategoryInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SaveCategoryCommand(null, input), ct), context, StatusCodes.Status201Created))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/categories/{id:guid}", async (Guid id, VfitCategoryInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SaveCategoryCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapDelete("/categories/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new DeleteCategoryCommand(id), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPost("/products", async (VfitProductInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SaveProductCommand(null, input), ct), context, StatusCodes.Status201Created))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/products/{id:guid}", async (Guid id, VfitProductInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SaveProductCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapDelete("/products/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new DeleteProductCommand(id), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/products/{id:guid}/skus", async (Guid id, VfitSkusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SaveSkusCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapPost("/products/{id:guid}/images", UploadAsync).DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(6 * 1024 * 1024)).RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/products/{id:guid}/images", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new ListProductImagesQuery(id), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapDelete("/products/{id:guid}/images/{imageId:guid}", async (Guid id, Guid imageId, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new DeleteProductImageCommand(id, imageId), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/images/{id:guid}", ImageAsync).AllowAnonymous();
    }

    private static async Task<IResult> UploadAsync(Guid id, IFormFile file, ISender sender, HttpContext context, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return VirtualFitResponse.From(await sender.Send(new UploadProductImageCommand(id, stream, file.Length), cancellationToken),
            context, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ImageAsync(Guid id, ISender sender, HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductImageQuery(id), cancellationToken);
        if (result.IsFailure) return VirtualFitResponse.From(result, context);
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers.CacheControl = "private, max-age=300";
        return Results.Bytes(result.Value.Content, result.Value.ContentType);
    }
}
