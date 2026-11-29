namespace OnePortal.Contract.Services.V1.Automation;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListAutomationJobsQuery : IQuery<IReadOnlyList<AutomationJobView>>;
