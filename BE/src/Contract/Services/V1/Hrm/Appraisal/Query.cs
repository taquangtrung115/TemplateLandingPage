namespace OnePortal.Contract.Services.V1.Hrm.Appraisal;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListCyclesQuery() : IQuery<IReadOnlyList<CycleView>>;
public sealed record ListPerformanceReviewsQuery(Guid? CycleId, bool Self) : IQuery<IReadOnlyList<ReviewView>>;
