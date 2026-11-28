namespace OnePortal.Contract.Services.V1.Hrm.Appraisal;

using OnePortal.Contract.Abstractions.Message;

public sealed record CycleInput(string? Name, DateOnly StartDate, DateOnly EndDate, DateOnly DueDate, string? Status, int ExpectedRevision, IReadOnlyList<AppraisalCriterion>? Criteria = null);
public sealed record PerformanceInput(Guid CycleId, Guid EmployeeId, decimal? Score, string? Feedback, bool Finalize, int ExpectedRevision, IReadOnlyList<AppraisalScore>? Scores = null);

public sealed record SaveCycleCommand(Guid Id, CycleInput Input) : ICommand<Guid>;
public sealed record SavePerformanceReviewCommand(Guid Id, PerformanceInput Input, bool Self) : ICommand<Guid>;
public sealed record SubmitSelfReviewCommand(Guid Id, PerformanceInput Input) : ICommand<Guid>;
