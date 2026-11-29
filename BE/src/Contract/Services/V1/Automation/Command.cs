namespace OnePortal.Contract.Services.V1.Automation;

using OnePortal.Contract.Abstractions.Message;

public sealed record UpdateAutomationJobCommand(
    string Key, int Revision, bool Enabled, string LocalTime, int IntervalDays, int MonthDay, int Quantity
) : ICommand<bool>;

public sealed record RunAutomationJobCommand(string Key, DateOnly? WorkDay) : ICommand<bool>;
