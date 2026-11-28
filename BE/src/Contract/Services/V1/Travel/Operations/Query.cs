namespace OnePortal.Contract.Services.V1.Travel.Operations;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetTravelOperationsQuery(string Section, int Page) : IQuery<object>;
public sealed record GetGuideScheduleQuery(Guid GuideId, DateTimeOffset From, DateTimeOffset To) : IQuery<object>;
