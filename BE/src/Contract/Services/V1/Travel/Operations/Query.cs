namespace OnePortal.Contract.Services.V1.Travel.Operations;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetTravelOperationsQuery(string Section, int Page, bool IncludePageInfo = false) : IQuery<object>;
public sealed record GetGuideScheduleQuery(Guid GuideId, DateTimeOffset From, DateTimeOffset To) : IQuery<object>;
public sealed record GetDepartureReadinessQuery(int Days, int Page) : IQuery<object>;
public sealed record GetTravelManifestQuery(Guid DepartureId) : IQuery<object>;
