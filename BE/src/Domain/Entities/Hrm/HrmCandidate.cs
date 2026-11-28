namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmCandidate : TenantEntity<Guid>
{
    public HrmCandidate() => Id = Guid.NewGuid();

    public Guid JobId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string ResumeUrl { get; set; } = "";
    public string CoverLetter { get; set; } = "";
    public string Stage { get; set; } = "Applied";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? InterviewAtUtc { get; set; }
    public Guid? EmployeeId { get; set; }
    public int Revision { get; set; } = 1;
}
