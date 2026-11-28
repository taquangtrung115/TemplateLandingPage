namespace OnePortal.Presentation.APIs.VirtualFit;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class VirtualFitInventoryApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/virtualfit").WithTags("VirtualFit");
        group.MapGet("/inventory/skus", async (string? search, string? categorySlug, bool? lowStockOnly, int? page, int? pageSize, Guid? productId, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetInventoryQuery(new(search, categorySlug, lowStockOnly == true, page ?? 1, pageSize ?? 25, productId)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPost("/inventory/adjust", async (VfitAdjustmentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new AdjustInventoryCommand(input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/inventory/ledger", async (string? skuCode, DateOnly? from, DateOnly? to, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetLedgerQuery(new(skuCode, from, to, page ?? 1, pageSize ?? 25)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/inventory/receipts", async (string? search, string? status, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetReceiptsQuery(new(search, status, page ?? 1, pageSize ?? 25)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPost("/inventory/receipts", async (VfitReceiptInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new CreateReceiptCommand(input), ct), context, StatusCodes.Status201Created))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/inventory/receipts/{id:guid}/complete", async (Guid id, VfitReceiptStatusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SetReceiptStatusCommand(id, input, true), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/inventory/receipts/{id:guid}/cancel", async (Guid id, VfitReceiptStatusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SetReceiptStatusCommand(id, input, false), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
    }
}
