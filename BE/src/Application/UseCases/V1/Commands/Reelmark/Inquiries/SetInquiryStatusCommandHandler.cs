namespace OnePortal.Application.UseCases.V1.Commands.Reelmark.Inquiries;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;

public sealed class SetInquiryStatusCommandHandler(IReelmarkStore store) : ICommandHandler<SetInquiryStatusCommand, InquiryReceipt>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<InquiryReceipt>> Handle(SetInquiryStatusCommand request, CancellationToken cancellationToken) =>
        _store.SetInquiryStatusAsync(request, cancellationToken);
}
