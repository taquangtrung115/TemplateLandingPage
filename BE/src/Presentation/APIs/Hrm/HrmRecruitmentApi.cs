namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.RateLimiting;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmRecruitmentApi : IEndpoint
{
    public const string CareersRatePolicy = "hrm-careers";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Recruitment");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var careers = hrm.MapGroup("/careers").AllowAnonymous();

        admin.MapGet("/recruitment/jobs", async (int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListJobsQuery(null, false, page), ct), context));

        careers.MapGet("/jobs", async (int? page, bool? demo, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListJobsQuery(null, true, page, demo == true), ct), context));

        careers.MapGet("/jobs/{slug}", async (string slug, int? page, bool? demo, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListJobsQuery(slug, true, page, demo == true), ct), context));

        admin.MapGet("/recruitment/applications", async (Guid? jobId, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListCandidatesQuery(jobId, page), ct), context));

        admin.MapPost("/recruitment/jobs", async (JobInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveJobCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/recruitment/jobs/{id:guid}", async (Guid id, JobInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveJobCommand(id, input), ct), context));

        careers.MapPost("/apply", async (CandidateInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ApplyForJobCommand(input), ct), context, StatusCodes.Status201Created)).RequireRateLimiting(CareersRatePolicy);

        admin.MapPut("/recruitment/applications/{id:guid}/stage", async (Guid id, CandidateStageInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SetCandidateStageCommand(id, input), ct), context));

        admin.MapPost("/recruitment/applications/{id:guid}/hire", async (Guid id, HireInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new HireCandidateCommand(id, input), ct), context));
    }
}
