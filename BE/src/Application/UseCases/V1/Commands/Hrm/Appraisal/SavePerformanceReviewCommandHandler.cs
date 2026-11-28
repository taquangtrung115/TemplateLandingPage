namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed class SavePerformanceReviewCommandHandler(IHrmStore store) : ICommandHandler<SavePerformanceReviewCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SavePerformanceReviewCommand request, CancellationToken cancellationToken) =>
        _store.SavePerformanceReviewAsync(request.Id, request.Input, request.Self, cancellationToken);
}
