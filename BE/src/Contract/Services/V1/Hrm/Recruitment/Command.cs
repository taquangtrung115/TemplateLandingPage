namespace OnePortal.Contract.Services.V1.Hrm.Recruitment;

using OnePortal.Contract.Abstractions.Message;

public sealed record JobInput(string? Slug, string? Title, string? Description, Guid DepartmentId, Guid BranchId, DateOnly? Deadline, string? Status, int ExpectedRevision);
public sealed record CandidateInput(string? Slug, string? FullName, string? Email, string? Phone, string? ResumeUrl, string? CoverLetter);
public sealed record CandidateStageInput(string? Stage, DateTimeOffset? InterviewAt, int ExpectedRevision);
public sealed record HireInput(string? EmployeeCode, Guid PositionId, DateOnly HireDate, decimal ProbationSalary, int ExpectedRevision,
    DateOnly? ProbationEndDate = null);

public sealed record SaveJobCommand(Guid Id, JobInput Input) : ICommand<Guid>;
public sealed record ApplyForJobCommand(CandidateInput Input) : ICommand<Guid>;
public sealed record SetCandidateStageCommand(Guid Id, CandidateStageInput Input) : ICommand<bool>;
public sealed record HireCandidateCommand(Guid Id, HireInput Input) : ICommand<Guid>;
