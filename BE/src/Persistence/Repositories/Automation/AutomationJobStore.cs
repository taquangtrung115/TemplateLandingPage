namespace OnePortal.Persistence.Repositories.Automation;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Services.V1.Automation;

public sealed class AutomationJobStore(ApplicationDbContext database) : IAutomationJobStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<AutomationJobView>> ListAsync(CancellationToken cancellationToken)
    {
        var json = await database.Database.SqlQueryRaw<string>("SELECT automation.get_jobs()::text AS \"Value\"")
            .SingleAsync(cancellationToken);
        return JsonSerializer.Deserialize<AutomationJobView[]>(json, Json) ?? [];
    }

    public Task<bool> UpdateAsync(UpdateAutomationJobCommand request, TimeOnly time, Guid actor, CancellationToken cancellationToken) =>
        database.Database.SqlQuery<bool>($"""
            SELECT automation.update_job({request.Key}, {request.Revision}, {request.Enabled}, {time},
                {request.IntervalDays}, {request.MonthDay}, {request.Quantity}, {actor}) AS "Value"
            """).SingleAsync(cancellationToken);

    public Task<bool> QueueAsync(RunAutomationJobCommand request, Guid actor, CancellationToken cancellationToken) =>
        database.Database.SqlQuery<bool>($"""
            SELECT automation.request_job_run({request.Key}, {request.WorkDay}::date, {actor}) AS "Value"
            """).SingleAsync(cancellationToken);
}
