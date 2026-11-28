namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed class SubmitSelfReviewCommandHandler(IHrmStore store) : ICommandHandler<SubmitSelfReviewCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SubmitSelfReviewCommand request, CancellationToken cancellationToken) =>
        _store.SubmitSelfReviewAsync(request.Id, request.Input, cancellationToken);
}
