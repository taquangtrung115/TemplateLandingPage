namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed class SetPayrollStatusCommandHandler(IHrmStore store) : ICommandHandler<SetPayrollStatusCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(SetPayrollStatusCommand request, CancellationToken cancellationToken) =>
        _store.SetPayrollStatusAsync(request.Id, request.Input, cancellationToken);
}
