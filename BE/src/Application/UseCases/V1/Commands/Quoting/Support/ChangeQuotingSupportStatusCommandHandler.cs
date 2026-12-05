namespace OnePortal.Application.UseCases.V1.Commands.Quoting.Support;
using OnePortal.Application.UseCases.V1.Quoting.Support.Helpers;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Services.V1.Quoting.Support;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;
public sealed class ChangeQuotingSupportStatusCommandHandler(IQuotingSupportRepository repository, IUnitOfWork unitOfWork) : ICommandHandler<ChangeQuotingSupportStatusCommand, ChangeQuotingSupportStatusResult>
{
    #region Fields
    private readonly IQuotingSupportRepository _repository = repository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    #endregion

    #region Request handling
    public async Task<Result<ChangeQuotingSupportStatusResult>> Handle(ChangeQuotingSupportStatusCommand request, CancellationToken cancellationToken)
    {
        if (!QuotingSupportStatusRules.TryParse(request.Status, out var status))
            return Result.Failure<ChangeQuotingSupportStatusResult>(QuotingSupportStatusRules.Invalid);

        var support = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (support is null) return Result.Failure<ChangeQuotingSupportStatusResult>(new Error("QuotingSupport.NotFound", "Không tìm thấy yêu cầu hỗ trợ."));
        if (support.Revision != request.ExpectedRevision) return Result.Failure<ChangeQuotingSupportStatusResult>(new Error("QuotingSupport.Conflict", "Yêu cầu đã được cập nhật. Tải lại bảng trước khi đổi trạng thái."));
        support.ChangeStatus(status, request.UserId);
        _repository.Update(support);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new ChangeQuotingSupportStatusResult(QuotingSupportResponseMapper.From(support)));
    }
    #endregion
}
