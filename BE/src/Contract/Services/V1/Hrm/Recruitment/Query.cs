namespace OnePortal.Contract.Services.V1.Hrm.Recruitment;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListJobsQuery(string? Slug, bool Public, int? Page, bool DemoPreview = false) : IQuery<IReadOnlyList<JobView>>;
public sealed record ListCandidatesQuery(Guid? JobId, int? Page) : IQuery<IReadOnlyList<CandidateView>>;
