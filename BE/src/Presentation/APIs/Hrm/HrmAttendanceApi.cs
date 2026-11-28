namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.RateLimiting;
using OnePortal.Contract.Services.V1.Hrm.Attendance;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmAttendanceApi : IEndpoint
{
    public const string PunchRatePolicy = "hrm-punch";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Attendance");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var me = hrm.MapGroup("/me").RequireAuthorization();

        admin.MapGet("/timeline", async (string? mode, DateOnly? anchorDate, Guid? departmentId, Guid? branchId, Guid? shiftId, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetTimelineQuery(mode, anchorDate, departmentId, branchId, shiftId, false, page), ct), context));

        me.MapGet("/schedule", async (string? mode, DateOnly? anchorDate, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetTimelineQuery(mode, anchorDate, null, null, null, true, page), ct), context));

        admin.MapGet("/shifts/definitions", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListShiftsQuery(), ct), context));

        admin.MapGet("/shifts/holidays", async (int? year, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListHolidaysQuery(year), ct), context));

        me.MapGet("/overview", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetSelfOverviewQuery(), ct), context));

        admin.MapGet("/attendance/periods", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListAttendancePeriodsQuery(), ct), context));

        me.MapGet("/timesheets", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListAttendancePeriodsQuery(), ct), context));

        admin.MapGet("/attendance/periods/{id:guid}/monthly", async (Guid id, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetTimesheetsQuery(id, false, page), ct), context));

        me.MapGet("/timesheets/{id:guid}", async (Guid id, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetTimesheetsQuery(id, true, page), ct), context));

        admin.MapGet("/attendance/daily", async (DateOnly? date, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListAttendanceDailyQuery(date, page), ct), context));

        admin.MapPost("/shifts/definitions", async (ShiftInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveShiftCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/shifts/definitions/{id:guid}", async (Guid id, ShiftInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveShiftCommand(id, input), ct), context));

        admin.MapPost("/shifts/holidays", async (HolidayInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveHolidayCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/shifts/holidays/{id:guid}", async (Guid id, HolidayInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveHolidayCommand(id, input), ct), context));

        admin.MapPost("/timeline/assign-batch", async (AssignShiftsInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new AssignShiftsCommand(input), ct), context));

        me.MapPost("/punches", async (GpsPunchInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new RecordGpsPunchCommand(input), ct), context)).RequireRateLimiting(PunchRatePolicy);

        admin.MapPost("/attendance/import-punches", async (ImportPunchesInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ImportPunchesCommand(input), ct), context));

        admin.MapPost("/attendance/periods", async (AttendancePeriodInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CreateAttendancePeriodCommand(input), ct), context, StatusCodes.Status201Created));

        admin.MapPost("/attendance/periods/{id:guid}/recalculate", async (Guid id, RevisionInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new RecalculateAttendanceCommand(id, input), ct), context));

        admin.MapPut("/attendance/periods/{id:guid}/lock", async (Guid id, RevisionInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new LockAttendanceCommand(id, input), ct), context));

        me.MapPost("/timesheets/{id:guid}/confirm", async (Guid id, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ConfirmTimesheetCommand(id), ct), context));
    }
}
