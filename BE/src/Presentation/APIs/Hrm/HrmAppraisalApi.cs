namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmAppraisalApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Appraisal");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var me = hrm.MapGroup("/me").RequireAuthorization();

        admin.MapGet("/appraisals/cycles", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListCyclesQuery(), ct), context));

        admin.MapGet("/appraisals/reviews", async (Guid? cycleId, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPerformanceReviewsQuery(cycleId, false), ct), context));

        me.MapGet("/appraisals", async (Guid? cycleId, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPerformanceReviewsQuery(cycleId, true), ct), context));

        admin.MapPost("/appraisals/cycles", async (CycleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveCycleCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/appraisals/cycles/{id:guid}", async (Guid id, CycleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveCycleCommand(id, input), ct), context));

        admin.MapPost("/appraisals/reviews", async (PerformanceInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SavePerformanceReviewCommand(Guid.Empty, input, false), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/appraisals/reviews/{id:guid}", async (Guid id, PerformanceInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SavePerformanceReviewCommand(id, input, false), ct), context));

        me.MapPut("/appraisals/{id:guid}", async (Guid id, PerformanceInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SubmitSelfReviewCommand(id, input), ct), context));
    }
}
