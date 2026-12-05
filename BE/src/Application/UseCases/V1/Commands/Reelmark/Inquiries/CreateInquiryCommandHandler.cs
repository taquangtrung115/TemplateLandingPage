namespace OnePortal.Application.UseCases.V1.Commands.Reelmark.Inquiries;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;

public sealed class CreateInquiryCommandHandler(IReelmarkStore store) : ICommandHandler<CreateInquiryCommand, InquiryReceipt>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<InquiryReceipt>> Handle(CreateInquiryCommand request, CancellationToken cancellationToken) =>
        _store.CreateInquiryAsync(request, cancellationToken);
}
