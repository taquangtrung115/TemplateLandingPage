namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Orders.Validators;

using FluentValidation;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(request => request.Input.CheckoutRequestId).NotEmpty().WithMessage("Thiếu mã yêu cầu đặt hàng.");
        RuleFor(request => request.Input.CustomerName).NotEmpty().MaximumLength(140).WithMessage("Kiểm tra tên người nhận.");
        RuleFor(request => request.Input.Items).Must(items => items is { Count: > 0 and <= 50 })
            .WithMessage("Giỏ hàng phải có từ 1 đến 50 dòng.");
    }
}
