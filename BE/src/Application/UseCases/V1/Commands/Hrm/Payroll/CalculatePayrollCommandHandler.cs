namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed class CalculatePayrollCommandHandler(IHrmStore store) : ICommandHandler<CalculatePayrollCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(CalculatePayrollCommand request, CancellationToken cancellationToken) =>
        _store.CalculatePayrollAsync(request.Input, cancellationToken);
}
