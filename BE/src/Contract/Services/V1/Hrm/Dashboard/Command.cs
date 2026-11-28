namespace OnePortal.Contract.Services.V1.Hrm.Dashboard;

using OnePortal.Contract.Abstractions.Message;

public sealed record AnnouncementInput(string? Title, string? Summary, string? Category);
public sealed record EventInput(string? Title, string? Description, string? Priority, DateOnly EventDate, TimeOnly StartTime, TimeOnly EndTime);

public sealed record CreateAnnouncementCommand(AnnouncementInput Input) : ICommand<Guid>;
public sealed record CreateEventCommand(EventInput Input) : ICommand<Guid>;
