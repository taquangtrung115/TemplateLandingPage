namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class SuggestInsuranceDeclarationsCommandHandler(IHrmStore store) : ICommandHandler<SuggestInsuranceDeclarationsCommand, int>
{
    private readonly IHrmStore _store = store;

    public Task<Result<int>> Handle(SuggestInsuranceDeclarationsCommand request, CancellationToken cancellationToken) =>
        _store.SuggestInsuranceDeclarationsAsync(request.AttendancePeriodId, cancellationToken);
}
