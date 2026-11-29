namespace OnePortal.Presentation.APIs.Hrm;

using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Presentation.Abstractions;
using OnePortal.Presentation.Authorization;

public sealed class HrmRequestsApi : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var hrm = app.MapGroup("/api/v1/hrm").WithTags("HRM Requests");
        var admin = hrm.MapGroup("/admin").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var me = hrm.MapGroup("/me").RequireAuthorization();

        admin.MapGet("/requests", async (string? kind, string? status, int? page, string? deadline, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListRequestsQuery(kind, status, false, page, deadline), ct), context));

        me.MapGet("/requests", async (string? kind, string? status, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListRequestsQuery(kind, status, true, page), ct), context));

        admin.MapGet("/vehicles", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListVehiclesQuery(false), ct), context));

        me.MapGet("/vehicles", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListVehiclesQuery(true), ct), context));

        admin.MapGet("/welfare/policies", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListBenefitPoliciesQuery(false), ct), context));
        me.MapGet("/welfare/policies", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListBenefitPoliciesQuery(true), ct), context));
        admin.MapPost("/welfare/policies", async (BenefitPolicyInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveBenefitPolicyCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));
        admin.MapPut("/welfare/policies/{id:guid}", async (Guid id, BenefitPolicyInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveBenefitPolicyCommand(id, input), ct), context));

        admin.MapGet("/leaves/balances", async (int? year, int? page, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListLeaveBalancesQuery(year, page), ct), context));
        admin.MapGet("/leaves/policy", async (ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new GetLeavePolicyQuery(), ct), context));
        admin.MapPut("/leaves/policy", async (LeavePolicyInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveLeavePolicyCommand(input), ct), context));

        me.MapPost("/requests", async (RequestInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SubmitRequestCommand(input), ct), context, StatusCodes.Status201Created));
        admin.MapPost("/employees/{employeeId:guid}/requests", async (Guid employeeId, RequestInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SubmitRequestCommand(input, employeeId), ct), context, StatusCodes.Status201Created));
        me.MapGet("/approvals", async (int? page, string? deadline, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ListManagerRequestsQuery(page, deadline), ct), context));
        me.MapPut("/approvals/{id:guid}", async (Guid id, ReviewRequestInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ReviewManagerRequestCommand(id, input), ct), context));

        admin.MapPut("/requests/{id:guid}/review", async (Guid id, ReviewRequestInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ReviewRequestCommand(id, input), ct), context));
        admin.MapPut("/requests/{id:guid}/approver", async (Guid id, ReassignApprovalInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new ReassignApprovalCommand(id, input), ct), context));

        me.MapPut("/requests/{id:guid}/cancel", async (Guid id, ReviewRequestInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new CancelRequestCommand(id, input), ct), context));

        admin.MapPost("/vehicles", async (VehicleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveVehicleCommand(Guid.Empty, input), ct), context, StatusCodes.Status201Created));

        admin.MapPut("/vehicles/{id:guid}", async (Guid id, VehicleInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveVehicleCommand(id, input), ct), context));

        admin.MapPut("/leaves/balances/{id:guid}", async (Guid id, LeaveBalanceInput input, ISender sender, HttpContext context, CancellationToken ct) =>
            HrmResponse.From(await sender.Send(new SaveLeaveBalanceCommand(id, input), ct), context));
    }
}
