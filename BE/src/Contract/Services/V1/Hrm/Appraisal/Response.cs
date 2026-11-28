namespace OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed record AppraisalCriterion(string Code, string Title, decimal Weight, decimal MaxScore);
public sealed record AppraisalScore(string Code, decimal Score);
public sealed record CycleView(Guid Id, string Name, DateOnly StartDate, DateOnly EndDate, DateOnly DueDate, string Status, int Revision, IReadOnlyList<AppraisalCriterion> Criteria);
public sealed record ReviewView(Guid Id, Guid CycleId, Guid EmployeeId, string EmployeeName, decimal? SelfScore, decimal? ManagerScore, string Feedback, string Status, int Revision,
    IReadOnlyList<AppraisalCriterion> Criteria, IReadOnlyList<AppraisalScore> SelfBreakdown, IReadOnlyList<AppraisalScore> ManagerBreakdown);
