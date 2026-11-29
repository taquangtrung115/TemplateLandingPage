namespace OnePortal.Application.Abstractions;

using OnePortal.Contract.Services.V1.Automation;

public interface IAutomationJobStore
{
    Task<IReadOnlyList<AutomationJobView>> ListAsync(CancellationToken cancellationToken);
    Task<bool> UpdateAsync(UpdateAutomationJobCommand request, TimeOnly time, Guid actor, CancellationToken cancellationToken);
    Task<bool> QueueAsync(RunAutomationJobCommand request, Guid actor, CancellationToken cancellationToken);
}
