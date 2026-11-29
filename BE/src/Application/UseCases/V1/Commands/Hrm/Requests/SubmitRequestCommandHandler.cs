namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class SubmitRequestCommandHandler(IHrmStore store) : ICommandHandler<SubmitRequestCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SubmitRequestCommand request, CancellationToken cancellationToken) =>
        _store.SubmitRequestAsync(request.Input, request.EmployeeId, cancellationToken);
}
