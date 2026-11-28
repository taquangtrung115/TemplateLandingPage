namespace OnePortal.Contract.Services.V1.Hrm.Dashboard;

public sealed record EmployeeStatusView(Guid Id, string EmployeeCode, string FullName, string WorkEmail, string Department, string Position, string? ShiftCode, DateTime? FirstInUtc, string Status, bool IsDemo);
public sealed record AttendanceChartView(DateOnly Day, int OnTime, int Away, int Late);
public sealed record AnnouncementView(Guid Id, string Title, string Summary, string Category, DateTime PublishedAtUtc, bool IsDemo);
public sealed record EventView(Guid Id, string Title, string Description, string Priority, DateOnly EventDate, TimeOnly StartTime, TimeOnly EndTime, bool IsDemo);
public sealed record DashboardView(DateOnly Today, int Headcount, int ExpiringContracts, int AwayToday, int ActiveCandidates, IReadOnlyList<AttendanceChartView> Attendance, IReadOnlyList<EmployeeStatusView> Employees, IReadOnlyList<AnnouncementView> Announcements, IReadOnlyList<EventView> Events, int PendingRequests);
