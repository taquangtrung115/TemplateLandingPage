namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class SaveBenefitPolicyCommandHandler(IHrmStore store) : ICommandHandler<SaveBenefitPolicyCommand, Guid>
{
    private readonly IHrmStore _store = store;
    public Task<Result<Guid>> Handle(SaveBenefitPolicyCommand request, CancellationToken cancellationToken) =>
        _store.SaveBenefitPolicyAsync(request.Id, request.Input, cancellationToken);
}
