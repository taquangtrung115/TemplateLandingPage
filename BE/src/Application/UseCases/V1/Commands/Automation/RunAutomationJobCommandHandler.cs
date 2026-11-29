namespace OnePortal.Application.UseCases.V1.Commands.Automation;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Automation;

public sealed class RunAutomationJobCommandHandler(IAutomationJobStore store, IRequestActor actor)
    : ICommandHandler<RunAutomationJobCommand, bool>
{
    public async Task<Result<bool>> Handle(RunAutomationJobCommand request, CancellationToken cancellationToken)
    {
        if (!actor.IsPlatformAdmin || actor.UserId is not Guid userId) return Result.Failure<bool>(TenancyErrors.Forbidden);
        if (await store.QueueAsync(request, userId, cancellationToken)) return Result.Success(true);
        return Result.Failure<bool>(new Error("Automation.Conflict", "Job phải đang bật, chưa có lượt chờ và ngày chạy nằm trong 90 ngày gần đây."));
    }
}
