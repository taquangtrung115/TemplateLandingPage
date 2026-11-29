namespace OnePortal.Persistence.Repositories.Hrm;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Persistence.Repositories.Tenancy;

public sealed partial class HrmStore
{
    private sealed record ApprovalStage(string Name, Guid? UserId, int? DueHours = null);
    private sealed record RequestWorkflow(ApprovalStage[] Stages, ApprovalDecisionView[] History);

    public async Task<Result<LeavePolicyView>> GetLeavePolicyAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<LeavePolicyView>();
        var policy = await ReadLeavePolicyAsync(ct);
        return Result.Success(new LeavePolicyView(policy?.ResetMonth ?? 1, policy?.ResetDay ?? 1,
            policy?.AnnualDays ?? 12, policy?.CarryoverLimit ?? 0, policy?.AllowProxyRequests ?? true,
            policy?.Revision ?? 0, LeaveYear(Today, policy), ReadFlows(policy)));
    }

    public Task<Result<bool>> SaveLeavePolicyAsync(LeavePolicyInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.ResetMonth is < 1 or > 12 || input.ResetDay is < 1 or > 28
            || input.AnnualDays is < 0 or > 366 || input.CarryoverLimit is < 0 or > 366
            || input.AnnualDays + input.CarryoverLimit > 366
            || decimal.Round(input.AnnualDays, 2) != input.AnnualDays || decimal.Round(input.CarryoverLimit, 2) != input.CarryoverLimit)
            return Invalid<bool>("Kiểm tra tháng, ngày reset và số ngày phép.");

        if (input.ApprovalFlows is { } flows)
        {
            if (flows.Count > 7 || flows.Any(flow => flow.Kind is not ("Leave" or "Overtime" or "Trip" or "Vehicle" or "Welfare" or "Insurance" or "Correction")
                || flow.Stages is null || flow.Stages.Count > 12 || flow.Stages.Any(stage => !Required(stage.Name, 100)
                    || stage.Approver is not ("Manager" or "HR" or "Employee") || stage.DueHours is < 1 or > 720
                    || (stage.Approver == "Employee" ? !stage.EmployeeId.HasValue : stage.EmployeeId.HasValue)))
                || flows.Select(flow => flow.Kind).Distinct().Count() != flows.Count)
                return Invalid<bool>("Kiểm tra loại đơn, người duyệt và hạn xử lý từ 1 đến 720 giờ.");
            var approvers = flows.SelectMany(flow => flow.Stages!).Where(stage => stage.EmployeeId.HasValue)
                .Select(stage => stage.EmployeeId!.Value).Distinct().ToArray();
            var validApprovers = from employee in database.HrmEmployees
                                 join user in database.Users on employee.UserId equals (Guid?)user.Id
                                 join membership in database.ApplicationRoles("hrm", database.CurrentTenantId) on user.Id equals membership.UserId
                                 where Enumerable.Contains(approvers, employee.Id) && employee.Status != "Terminated" && user.IsActive && membership.IsActive
                                 select employee.Id;
            if (approvers.Length > 0 && await validApprovers.CountAsync(ct) != approvers.Length)
                return Invalid<bool>("Người duyệt được chỉ định phải có tài khoản và quyền truy cập HRM.");
        }

        var policy = await database.HrmLeavePolicies.SingleOrDefaultAsync(ct);
        if ((policy?.Revision ?? 0) != input.ExpectedRevision) return Stale<bool>();
        if (policy is null)
        {
            policy = new HrmLeavePolicy();
            database.HrmLeavePolicies.Add(policy);
        }
        else policy.Revision++;
        policy.ResetMonth = input.ResetMonth;
        policy.ResetDay = input.ResetDay;
        policy.AnnualDays = input.AnnualDays;
        policy.CarryoverLimit = input.CarryoverLimit;
        policy.AllowProxyRequests = input.AllowProxyRequests;
        if (input.ApprovalFlows is not null) policy.ApprovalFlowsJson = JsonSerializer.Serialize(input.ApprovalFlows);
        return Result.Success(true);
    }, ct);

    public Task<Result<IReadOnlyList<RequestView>>> ListManagerRequestsAsync(int? page, CancellationToken ct, string? deadline = null)
    {
        if (!CanAccess(Access.Employee)) return Task.FromResult(Denied<IReadOnlyList<RequestView>>());
        var rows = database.HrmRequests.AsNoTracking().Where(row => row.Status == "Pending" && row.PendingApproverUserId == actor.UserId);
        return ReadRequestRowsAsync(rows, database.HrmEmployees.AsNoTracking(), page, ct, deadline);
    }

    public Task<Result<bool>> ReviewManagerRequestAsync(Guid id, ReviewRequestInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Decision is not ("Approved" or "Rejected") || !Fits(input.Note, 1000))
            return Invalid<bool>("Chọn duyệt hoặc từ chối và kiểm tra ghi chú.");
        var row = await database.HrmRequests.SingleOrDefaultAsync(entry => entry.Id == id && entry.PendingApproverUserId == actor.UserId, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        if (row.Status != "Pending" || ReadWorkflow(row) is not { } workflow || row.ApprovalStep >= workflow.Stages.Length)
            return Conflict<bool>("Đơn không còn ở cấp duyệt này.");
        AdvanceWorkflow(row, workflow, input.Decision, input.Note);
        return Result.Success(true);
    }, ct, Access.Employee);

    public Task<Result<bool>> ReassignApprovalAsync(Guid id, ReassignApprovalInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Reason, 1000)) return Invalid<bool>("Nhập lý do chuyển cấp duyệt.");
        var row = await database.HrmRequests.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        if (row.Status != "Pending" || row.PendingApproverUserId is null
            || ReadWorkflow(row) is not { } workflow || row.ApprovalStep >= workflow.Stages.Length)
            return Conflict<bool>("Đơn không có cấp duyệt đang chờ để chuyển người.");

        var approver = await (from employee in database.HrmEmployees.AsNoTracking()
                              join user in database.Users.AsNoTracking() on employee.UserId equals (Guid?)user.Id
                              join membership in database.ApplicationRoles("hrm", database.CurrentTenantId) on user.Id equals membership.UserId
                              where employee.Id == input.EmployeeId && employee.Id != row.EmployeeId &&
                                  employee.Status != "Terminated" && user.IsActive && membership.IsActive
                              select new { user.Id, employee.FullName }).SingleOrDefaultAsync(ct);
        if (approver is null || approver.Id == row.PendingApproverUserId)
            return Invalid<bool>("Chọn người duyệt khác có tài khoản HRM đang hoạt động.");

        var stage = workflow.Stages[row.ApprovalStep];
        workflow.Stages[row.ApprovalStep] = stage with { UserId = approver.Id };
        var note = $"{approver.FullName}: {Clean(input.Reason)}";
        SetWorkflow(row, workflow with { History = [..workflow.History, new ApprovalDecisionView(stage.Name, "Reassigned", note, Now, actor.UserId)] });
        row.Revision++;
        return Result.Success(true);
    }, ct);

    private Task<HrmLeavePolicy?> ReadLeavePolicyAsync(CancellationToken ct) =>
        database.HrmLeavePolicies.AsNoTracking().SingleOrDefaultAsync(ct);

    private static int LeaveYear(DateOnly date, HrmLeavePolicy? policy) =>
        date < new DateOnly(date.Year, policy?.ResetMonth ?? 1, policy?.ResetDay ?? 1) ? date.Year - 1 : date.Year;

    private static ApprovalFlowInput[] ReadFlows(HrmLeavePolicy? policy) =>
        policy is null ? [] : JsonSerializer.Deserialize<ApprovalFlowInput[]>(policy.ApprovalFlowsJson) ?? [];

    private async Task<Result<RequestWorkflow?>> PrepareWorkflowAsync(
        HrmLeavePolicy? policy, string kind, Guid employeeId, Guid? managerId, CancellationToken ct)
    {
        var rule = ReadFlows(policy).SingleOrDefault(flow => flow.Kind == kind);
        if (rule?.Stages is not { Count: > 0 } stages) return Result.Success<RequestWorkflow?>(null);
        var people = stages.Select(stage => stage.Approver == "Manager" ? managerId : stage.EmployeeId)
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToArray();
        var actors = await (from employee in database.HrmEmployees.AsNoTracking()
                            join user in database.Users.AsNoTracking() on employee.UserId equals (Guid?)user.Id
                            join membership in database.ApplicationRoles("hrm", database.CurrentTenantId) on user.Id equals membership.UserId
                            where Enumerable.Contains(people, employee.Id) && employee.Id != employeeId &&
                                employee.Status != "Terminated" && user.IsActive && membership.IsActive
                            select new { employee.Id, UserId = user.Id }).ToDictionaryAsync(row => row.Id, row => row.UserId, ct);
        var assigned = new List<ApprovalStage>();
        foreach (var stage in stages)
        {
            var id = stage.Approver == "Manager" ? managerId : stage.EmployeeId;
            if (stage.Approver == "HR") assigned.Add(new ApprovalStage(stage.Name!.Trim(), null, stage.DueHours));
            else if (id.HasValue && actors.TryGetValue(id.Value, out var userId))
                assigned.Add(new ApprovalStage(stage.Name!.Trim(), userId, stage.DueHours));
            else return Conflict<RequestWorkflow?>($"Cấp duyệt {stage.Name} chưa có người duyệt hợp lệ.");
        }
        return Result.Success<RequestWorkflow?>(new RequestWorkflow(assigned.ToArray(), []));
    }

    private static RequestWorkflow? ReadWorkflow(HrmRequest row) => row.ApprovalWorkflowJson is null
        ? null : JsonSerializer.Deserialize<RequestWorkflow>(row.ApprovalWorkflowJson);

    private static void SetWorkflow(HrmRequest row, RequestWorkflow workflow)
    {
        row.ApprovalWorkflowJson = JsonSerializer.Serialize(workflow);
        row.PendingApproverUserId = row.Status == "Pending" && row.ApprovalStep < workflow.Stages.Length
            ? workflow.Stages[row.ApprovalStep].UserId : null;
    }

    private void AdvanceWorkflow(HrmRequest row, RequestWorkflow workflow, string decision, string? note)
    {
        var now = Now;
        var stage = workflow.Stages[row.ApprovalStep];
        var updated = workflow with { History = [..workflow.History, new ApprovalDecisionView(stage.Name, decision, Clean(note), now, actor.UserId)] };
        if (decision == "Rejected")
        {
            row.Status = decision;
            row.ReviewedAtUtc = now;
            row.ReviewedByUserId = actor.UserId;
            row.ReviewNote = Clean(note);
        }
        else row.ApprovalStep++;
        row.Revision++;
        SetWorkflow(row, updated);
        SetApprovalDeadline(row, updated, now);
    }

    private static void SetApprovalDeadline(HrmRequest row, RequestWorkflow workflow, DateTime startedAt) =>
        row.ApprovalDueAtUtc = row.Status == "Pending" && row.ApprovalStep < workflow.Stages.Length &&
            workflow.Stages[row.ApprovalStep].DueHours is int hours ? startedAt.AddHours(hours) : null;

    private async Task<Result<IReadOnlyList<RequestView>>> ReadRequestRowsAsync(IQueryable<HrmRequest> requests,
        IQueryable<HrmEmployee> employees, int? page, CancellationToken ct, string? deadline = null)
    {
        var now = Now;
        var tomorrow = now.AddHours(24);
        if (deadline is not (null or "Overdue" or "DueSoon"))
            return Invalid<IReadOnlyList<RequestView>>("Bộ lọc hạn duyệt không hợp lệ.");
        if (deadline is not null)
            requests = requests.Where(row => row.Status == "Pending" && row.ApprovalDueAtUtc.HasValue
                && (deadline == "Overdue" ? row.ApprovalDueAtUtc <= now : row.ApprovalDueAtUtc > now && row.ApprovalDueAtUtc <= tomorrow));
        var query = from row in requests
                    join employee in employees on row.EmployeeId equals employee.Id
                    select new { Row = row, employee.FullName };
        var ordered = deadline is null
            ? query.OrderByDescending(item => item.Row.CreatedAtUtc)
            : query.OrderBy(item => item.Row.ApprovalDueAtUtc).ThenByDescending(item => item.Row.CreatedAtUtc);
        var rows = await ordered.ThenBy(item => item.Row.Id).Skip(Offset(page)).Take(Rows).ToListAsync(ct);
        return Result.Success<IReadOnlyList<RequestView>>(rows.Select(item =>
        {
            var row = item.Row;
            var flow = ReadWorkflow(row);
            var stage = row.Status != "Pending" ? null : flow is not null && row.ApprovalStep < flow.Stages.Length
                ? flow.Stages[row.ApprovalStep].Name : "HR duyệt cuối";
            return new RequestView(row.Id, row.EmployeeId, item.FullName, row.VehicleId, row.Kind, row.Subject, row.Note,
                row.StartDate, row.EndDate, row.StartTime, row.EndTime, row.Quantity, row.Status, row.ReviewNote,
                row.CreatedAtUtc, row.Revision, row.BenefitPolicyId, row.BenefitType, row.PayoutMode, row.ApprovedAmount,
                row.InsuranceReferenceSalary, row.ChildCount, row.LeaveType, row.SubmittedByUserId, stage,
                row.PendingApproverUserId.HasValue, flow?.History, row.Status == "Pending" ? row.ApprovalDueAtUtc : null,
                row.Status == "Pending" && row.ApprovalDueAtUtc is { } due && due <= now);
        }).ToArray());
    }
}
