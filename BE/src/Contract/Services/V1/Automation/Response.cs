namespace OnePortal.Contract.Services.V1.Automation;

public sealed record AutomationRunView(string Status, DateTimeOffset StartedAt, int? Affected, string? Detail,
    DateOnly? WorkDay = null, bool IsManual = false);

public sealed record AutomationJobView(string Key, string AppKey, string Title, string Description, string Cadence,
    int IntervalDays, int MonthDay, string LocalTime, int Quantity, bool AdjustableQuantity, bool Enabled,
    DateTimeOffset? NextRunAt, int Revision, IReadOnlyList<AutomationRunView> Runs, DateOnly? RequestedFor = null);
