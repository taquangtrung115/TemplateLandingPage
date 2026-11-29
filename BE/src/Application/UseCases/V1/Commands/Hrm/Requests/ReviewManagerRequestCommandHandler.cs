namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ReviewManagerRequestCommandHandler(IHrmStore store) : ICommandHandler<ReviewManagerRequestCommand, bool>
{
    public Task<Result<bool>> Handle(ReviewManagerRequestCommand request, CancellationToken cancellationToken) =>
        store.ReviewManagerRequestAsync(request.Id, request.Input, cancellationToken);
}
