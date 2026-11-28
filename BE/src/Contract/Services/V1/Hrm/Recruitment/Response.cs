namespace OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed record JobView(Guid Id, string Slug, string Title, string Description, Guid DepartmentId, string DepartmentName, Guid BranchId, string BranchName, DateOnly? Deadline, string Status, int Revision);
public sealed record CandidateView(Guid Id, Guid JobId, string JobTitle, string FullName, string Email, string Phone, string ResumeUrl, string CoverLetter, string Stage, DateTime CreatedAtUtc, DateTime? InterviewAtUtc, Guid? EmployeeId, int Revision);
