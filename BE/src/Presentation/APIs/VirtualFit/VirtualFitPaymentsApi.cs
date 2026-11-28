namespace OnePortal.Presentation.APIs.VirtualFit;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class VirtualFitPaymentsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/virtualfit").WithTags("VirtualFit");
        group.MapGet("/payments/config", async (ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetPaymentConfigQuery(), ct), context))
            .AllowAnonymous();

        group.MapPut("/payments/config", async (VfitPaymentConfigInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new SavePaymentConfigCommand(input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPost("/payments/momo-confirm", async (VfitMomoConfirmInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new ConfirmMomoCommand(input), ct), context))
            .AllowAnonymous().RequireRateLimiting("virtualfit-payment");

        group.MapPost("/payments/bank-confirm", async (VfitBankConfirmInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new ConfirmBankCommand(input), ct), context))
            .AllowAnonymous().RequireRateLimiting("virtualfit-payment");

        group.MapGet("/payments", async (string? search, string? status, string? channel, int? page, int? pageSize, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new GetPaymentsQuery(new(search, status, channel, page ?? 1, pageSize ?? 25)), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapPut("/payments/{id:guid}/verify", async (Guid id, VfitVerifyPaymentInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            VirtualFitResponse.From(await sender.Send(new VerifyPaymentCommand(id, input), ct), context))
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
    }
}
