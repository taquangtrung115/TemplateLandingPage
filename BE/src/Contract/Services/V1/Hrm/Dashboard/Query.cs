namespace OnePortal.Contract.Services.V1.Hrm.Dashboard;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetDashboardQuery(string? ChartScope, Guid? DepartmentId) : IQuery<DashboardView>;
