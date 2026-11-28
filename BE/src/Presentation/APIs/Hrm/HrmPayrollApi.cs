namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmPayrollApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Payroll");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var me = hrm.MapGroup("/me").RequireAuthorization();

        admin.MapGet("/payroll/periods", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPayrollPeriodsQuery(), ct), context));

        admin.MapGet("/payroll/periods/{periodId:guid}/payslips", async (Guid periodId, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPayslipsQuery(periodId, null, false, page), ct), context));

        me.MapGet("/payslips", async (int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPayslipsQuery(null, null, true, page), ct), context));

        me.MapGet("/payslips/{id:guid}", async (Guid id, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListPayslipsQuery(null, id, true, page), ct), context));

        admin.MapPost("/payroll/estimate", async (PayEstimateInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new EstimatePayQuery(input), ct), context));

        admin.MapPost("/payroll/periods", async (PayrollInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CalculatePayrollCommand(input), ct), context));

        admin.MapPut("/payroll/periods/{id:guid}/status", async (Guid id, PayrollStatusInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SetPayrollStatusCommand(id, input), ct), context));
    }
}
