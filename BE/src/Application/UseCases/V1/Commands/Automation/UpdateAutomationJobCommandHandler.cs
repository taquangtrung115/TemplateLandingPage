namespace OnePortal.Application.UseCases.V1.Commands.Automation;

using System.Globalization;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Automation;

public sealed class UpdateAutomationJobCommandHandler(IAutomationJobStore store, IRequestActor actor)
    : ICommandHandler<UpdateAutomationJobCommand, bool>
{
    public async Task<Result<bool>> Handle(UpdateAutomationJobCommand request, CancellationToken cancellationToken)
    {
        if (!actor.IsPlatformAdmin || actor.UserId is not Guid userId) return Result.Failure<bool>(TenancyErrors.Forbidden);
        if (string.IsNullOrWhiteSpace(request.Key) || request.Key.Length > 80 || request.Revision < 1
            || request.IntervalDays is < 1 or > 30 || request.MonthDay is < 1 or > 28 || request.Quantity is < 1 or > 20
            || !TimeOnly.TryParseExact(request.LocalTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return Result.Failure<bool>(new Error("Automation.Invalid", "Kiểm tra giờ chạy, chu kỳ và số lượng."));

        var saved = await store.UpdateAsync(request, time, userId, cancellationToken);
        return saved ? Result.Success(true) : Result.Failure<bool>(
            new Error("Automation.Conflict", "Cấu hình đã thay đổi. Tải lại danh sách trước khi lưu."));
    }
}
