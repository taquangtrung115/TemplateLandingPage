namespace OnePortal.Presentation.APIs.VirtualFit;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class VirtualFitOrdersApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/virtualfit").WithTags("VirtualFit");
        group.MapPost("/cart/validate", async (VfitCartInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new ValidateCartQuery(input.Items), ct), context)).AllowAnonymous();

        group.MapPost("/orders", async (VfitOrderInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new CreateOrderCommand(input), ct), context, StatusCodes.Status201Created))
            .AllowAnonymous().RequireRateLimiting("virtualfit-checkout");

        group.MapGet("/orders/track", async (string orderCode, string phone, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new TrackOrderQuery(orderCode, phone), ct), context))
            .AllowAnonymous().RequireRateLimiting("virtualfit-track");

        group.MapGet("/orders", async (string? search, string? status, string? paymentStatus, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetOrdersQuery(new(search, status, paymentStatus, page ?? 1, pageSize ?? 25)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/orders/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetOrderQuery(id), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/orders/{id:guid}/status", async (Guid id, VfitOrderStatusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SetOrderStatusCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/dashboard", async (ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetDashboardQuery(), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
    }
}
