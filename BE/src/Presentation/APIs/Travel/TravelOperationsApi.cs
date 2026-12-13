namespace OnePortal.Presentation.APIs.Travel;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class TravelOperationsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/travel/admin").WithTags("Travel operations")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);

        group.MapGet("/{section}", async (string section, int? page, bool? includePageInfo, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new GetTravelOperationsQuery(section, page ?? 1, includePageInfo == true), ct), context));

        group.MapGet("/guides/{guideId:guid}/schedule", async (Guid guideId, DateTimeOffset from, DateTimeOffset to, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new GetGuideScheduleQuery(guideId, from, to), ct), context));

        group.MapGet("/departure-readiness", async (int? days, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return TravelResponse.From(await sender.Send(new GetDepartureReadinessQuery(days ?? 7, page ?? 1), ct), context);
        });
        group.MapGet("/departures/{id:guid}/manifest", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return TravelResponse.From(await sender.Send(new GetTravelManifestQuery(id), ct), context);
        });

        group.MapPost("/tours", async (TourInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelTourCommand(null, input), ct), context));

        group.MapPut("/tours/{id:guid}", async (Guid id, TourInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelTourCommand(id, input), ct), context));

        group.MapPost("/guides", async (TravelGuideInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelGuideCommand(null, input), ct), context));

        group.MapPut("/guides/{id:guid}", async (Guid id, TravelGuideInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelGuideCommand(id, input), ct), context));

        group.MapPost("/departures", async (TravelDepartureInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelDepartureCommand(null, input), ct), context));

        group.MapPut("/departures/{id:guid}", async (Guid id, TravelDepartureInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelDepartureCommand(id, input), ct), context));

        group.MapPost("/guide-blocks", async (TravelGuideBlockInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelGuideBlockCommand(input), ct), context));

        group.MapDelete("/guide-blocks/{id:guid}", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new RemoveTravelGuideBlockCommand(id), ct), context));

        group.MapPut("/settings", async (TravelSettingsInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new SaveTravelSettingsCommand(input), ct), context));

        group.MapPut("/tickets/{id:guid}", async (Guid id, TravelTicketReply input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new ReplyTravelTicketCommand(id, input), ct), context));

        group.MapPut("/bookings/{id:guid}/cancel", async (Guid id, CancelConfirmedBookingInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new CancelConfirmedBookingCommand(id, input), ct), context));

        group.MapPut("/payments/{id:guid}", async (Guid id, TravelPaymentReview input, ISender sender, HttpContext context, CancellationToken ct) =>
            TravelResponse.From(await sender.Send(new ReviewTravelPaymentCommand(id, input), ct), context));
    }
}
