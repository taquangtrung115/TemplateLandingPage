namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmDashboardApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Dashboard");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);

        admin.MapGet("/dashboard", async (string? chartScope, Guid? departmentId, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetDashboardQuery(chartScope, departmentId), ct), context));

        admin.MapPost("/announcements", async (AnnouncementInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CreateAnnouncementCommand(input), ct), context, StatusCodes.Status201Created));

        admin.MapPost("/schedule-events", async (EventInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CreateEventCommand(input), ct), context, StatusCodes.Status201Created));
    }
}
