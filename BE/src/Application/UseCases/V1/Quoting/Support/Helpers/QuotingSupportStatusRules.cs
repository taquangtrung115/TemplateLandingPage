namespace OnePortal.Application.UseCases.V1.Quoting.Support.Helpers;

using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Domain.Entities.Quoting;

internal static class QuotingSupportStatusRules
{
    internal static readonly Error Invalid = new("QuotingSupport.InvalidStatus", "Trạng thái hỗ trợ không hợp lệ.");

    internal static bool TryParse(string? value, out QuotingSupportStatus status) =>
        Enum.TryParse(value, out status) && string.Equals(value, Enum.GetName(status), StringComparison.Ordinal);
}
