namespace OnePortal.Presentation.APIs.Reelmark;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Catalog;
using OnePortal.Contract.Services.V1.Reelmark.Content;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class ReelmarkApi : IEndpoint
{
    public const string ContactRatePolicy = "reelmark-contact";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/reelmark").WithTags("Reelmark");
        group.MapGet("/products", async (int? page, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(new GetReelmarkProductsQuery(page ?? 1), cancellationToken), context)).AllowAnonymous();
        group.MapGet("/content", async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(new GetReelmarkContentQuery(false), cancellationToken), context)).AllowAnonymous();
        group.MapGet("/admin/content", async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(new GetReelmarkContentQuery(true), cancellationToken), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapPut("/admin/content", async (SaveReelmarkContentCommand request, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(request, cancellationToken), context)).RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024));
        group.MapPost("/inquiries", async (CreateInquiryCommand request, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(request, cancellationToken), context, StatusCodes.Status201Created))
            .AllowAnonymous().RequireRateLimiting(ContactRatePolicy);

        group.MapPut("/admin/inquiries/{id:guid}", async (Guid id, SetInquiryStatusCommand request, ISender sender, HttpContext context, CancellationToken ct) =>
            Respond(await sender.Send(request with { Id = id }, ct), context)).RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/admin/inquiries", async (int? page, string? status, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
            Respond(await sender.Send(new GetInquiriesQuery(page ?? 1, status), cancellationToken), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
    }

    private static IResult Respond<T>(Result<T> result, HttpContext context, int status = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (result.IsSuccess) return Results.Json(result, statusCode: status);
        if (result is IValidationResult validation) return Results.BadRequest(new { errors = validation.Errors });
        var errorStatus = result.Error.Code switch
        {
            "Reelmark.NotFound" => StatusCodes.Status404NotFound,
            "Reelmark.Forbidden" => StatusCodes.Status403Forbidden,
            "Reelmark.Conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
        return Results.Json(new { error = result.Error }, statusCode: errorStatus);
    }
}
