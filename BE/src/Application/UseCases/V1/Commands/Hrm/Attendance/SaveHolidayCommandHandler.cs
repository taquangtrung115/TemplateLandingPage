namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class SaveHolidayCommandHandler(IHrmStore store) : ICommandHandler<SaveHolidayCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveHolidayCommand request, CancellationToken cancellationToken) =>
        _store.SaveHolidayAsync(request.Id, request.Input, cancellationToken);
}
