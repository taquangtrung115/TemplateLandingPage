namespace OnePortal.Application.UseCases.V1.Commands.Reelmark.Inquiries.Validators;

using FluentValidation;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;
using System.Net.Mail;

public sealed class CreateInquiryCommandValidator : AbstractValidator<CreateInquiryCommand>
{
    public CreateInquiryCommandValidator()
    {
        RuleFor(command => command.RequestId).NotEmpty().WithMessage("Yêu cầu liên hệ thiếu mã gửi.");
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100).WithMessage("Nhập họ tên tối đa 100 ký tự.");
        RuleFor(command => command.Email).MaximumLength(150).Must(email =>
            MailAddress.TryCreate(email?.Trim(), out var address) && address.Address == email!.Trim())
            .WithMessage("Nhập email hợp lệ tối đa 150 ký tự.");
        RuleFor(command => command.Phone).MaximumLength(20).Matches(@"^[+0-9() .-]{8,20}$")
            .When(command => !string.IsNullOrWhiteSpace(command.Phone)).WithMessage("Số điện thoại không hợp lệ.");
        RuleFor(command => command.Company).MaximumLength(150).WithMessage("Đơn vị hoặc khu vực tối đa 150 ký tự.");
        RuleFor(command => command.Need).NotEmpty().MaximumLength(40).Matches(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")
            .WithMessage("Chọn nhu cầu tư vấn hợp lệ.");
        RuleFor(command => command.ProductId).Must(id => id != Guid.Empty).WithMessage("Sản phẩm không hợp lệ.");
        RuleFor(command => command.Message).MaximumLength(1500).WithMessage("Lời nhắn tối đa 1500 ký tự.");
    }
}
