namespace OnePortal.Application.UseCases.V1.Commands.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class ReviewTravelPaymentCommandHandler(ITravelStore store) : ICommandHandler<ReviewTravelPaymentCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(ReviewTravelPaymentCommand request, CancellationToken cancellationToken) =>
        _store.ReviewPaymentAsync(request.Id, request.Input, cancellationToken);
}
