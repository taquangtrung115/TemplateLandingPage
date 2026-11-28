namespace OnePortal.Presentation.APIs.VirtualFit;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class VirtualFitBillsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/virtualfit").WithTags("VirtualFit");
        group.MapGet("/bills/track", async (string? billNumber, string? orderCode, string phone, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new TrackBillQuery(billNumber, orderCode, phone), ct), context))
            .AllowAnonymous().RequireRateLimiting("virtualfit-track");

        group.MapGet("/bills", async (string? search, string? status, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetBillsQuery(new(search, status, page ?? 1, pageSize ?? 25)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/bills/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetBillQuery(id), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPost("/bills/issue-from-order/{orderId:guid}", async (Guid orderId, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new IssueBillCommand(orderId), ct), context, StatusCodes.Status201Created))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/bills/{id:guid}/void", async (Guid id, VfitVoidBillInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new VoidBillCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
    }
}
