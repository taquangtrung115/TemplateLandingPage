namespace OnePortal.Persistence.Repositories.VirtualFit;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    private static readonly string[] Banks = ["MB", "VCB", "TCB"];

    #region Configuration and queries
    public async Task<Result<VfitPaymentConfigView>> GetPaymentConfigAsync(CancellationToken cancellationToken) =>
        ConfigView(await ReadPaymentConfigAsync(cancellationToken));

    public Task<Result<VfitPaymentConfigView>> SavePaymentConfigAsync(VfitPaymentConfigInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitPaymentConfigView>(async () =>
        {
            if (!Required(input.StoreName, 140) || !Fits(input.Address, 500) || !Fits(input.MomoPartnerName, 140)
                || !Fits(input.BankName, 140) || !Fits(input.BankBranch, 140) || !Fits(input.BankAccountName, 140)
                || (Clean(input.Hotline) is not null && Phone(input.Hotline) is null)
                || (Clean(input.MomoPhone) is not null && Phone(input.MomoPhone) is null)
                || (Clean(input.BankAccountNumber) is { } account && !Matches(account, "^[0-9]{6,19}$"))
                || (input.MomoEnabled && (Phone(input.MomoPhone) is not { } momo || momo.All(digit => digit == '0') || !Required(input.MomoPartnerName, 140)))
                || (input.BankEnabled && (!Banks.Contains(input.BankCode) || !Required(input.BankAccountName, 140)
                    || Clean(input.BankAccountNumber) is not { } bank || bank.All(digit => digit == '0')))
                || (Clean(input.MomoQrImageUrl) is { } qr && !Https(qr))
                || (Clean(input.MomoPayLinkTemplate) is { } link && !MomoLink(link)))
                return Invalid<VfitPaymentConfigView>("Kiểm tra tài khoản nhận, người thụ hưởng và địa chỉ QR hoặc liên kết MoMo HTTPS.");
            var row = await database.VfitStorePaymentConfigs.SingleOrDefaultAsync(cancellationToken);
            if (row is not null && row.Revision != input.ExpectedRevision) return Conflict<VfitPaymentConfigView>();
            if (row is null)
            {
                if (input.ExpectedRevision != 0) return Conflict<VfitPaymentConfigView>();
                row = Own(new VfitStorePaymentConfig());
                database.VfitStorePaymentConfigs.Add(row);
            }
            else
            {
                row.Revision++;
            }
            row.StoreName = input.StoreName.Trim();
            row.Hotline = Phone(input.Hotline);
            row.Address = Clean(input.Address);
            row.MomoEnabled = input.MomoEnabled;
            row.MomoPartnerName = Clean(input.MomoPartnerName);
            row.MomoPhone = Phone(input.MomoPhone);
            row.MomoQrImageUrl = Clean(input.MomoQrImageUrl);
            row.MomoPayLinkTemplate = Clean(input.MomoPayLinkTemplate);
            row.BankEnabled = input.BankEnabled;
            row.BankCode = Clean(input.BankCode);
            row.BankName = Clean(input.BankName);
            row.BankAccountNumber = Clean(input.BankAccountNumber);
            row.BankAccountName = Clean(input.BankAccountName);
            row.BankBranch = Clean(input.BankBranch);
            row.IsDemo = false;
            row.UpdatedAtUtc = DateTime.UtcNow;
            return ConfigView(row);
        }, cancellationToken);

    public async Task<Result<VfitPage<VfitPaymentView>>> GetPaymentsAsync(VfitPaymentFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitPaymentView>>();
        var search = Clean(filter.Search);
        if (!Fits(search, 120)) return Invalid<VfitPage<VfitPaymentView>>("Từ khóa quá dài.");
        var pattern = Pattern(search ?? "");
        var query = database.VfitPaymentTransactions.AsNoTracking()
            .Where(row => (filter.Status == null || row.Status == filter.Status) && (filter.Channel == null || row.Channel == filter.Channel)
                && (search == null || EF.Functions.ILike(row.OrderCode, pattern, "\\") || EF.Functions.ILike(row.TransactionCode, pattern, "\\")
                    || row.ProviderTransId != null && EF.Functions.ILike(row.ProviderTransId, pattern, "\\")));
        var page = await PageAsync(query.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id), filter.Page, filter.PageSize, cancellationToken);
        return Page(page, PaymentView);
    }
    #endregion

    #region Manual payment reconciliation
    public Task<Result<VfitPaymentSubmissionView>> ConfirmMomoAsync(VfitMomoConfirmInput input, CancellationToken cancellationToken) =>
        ConfirmPaymentAsync("MoMo", input.OrderCode, input.Amount, input.CustomerPhone, input.Note, input.MomoTransId, null, null,
            input.ExpectedConfigRevision, cancellationToken);

    public Task<Result<VfitPaymentSubmissionView>> ConfirmBankAsync(VfitBankConfirmInput input, CancellationToken cancellationToken) =>
        ConfirmPaymentAsync("BankVietQr", input.OrderCode, input.Amount, input.CustomerPhone, input.Note, null, input.BankCode, input.TransferMemo,
            input.ExpectedConfigRevision, cancellationToken);

    private Task<Result<VfitPaymentSubmissionView>> ConfirmPaymentAsync(string channel, string orderCode, decimal amount, string phone,
        string? note, string? providerId, string? bankCode, string? memo, int? expectedConfigRevision, CancellationToken cancellationToken) =>
        WriteAsync<VfitPaymentSubmissionView>(async () =>
        {
            var code = Clean(orderCode)?.ToUpperInvariant();
            var customerPhone = Phone(phone);
            var providerReference = Clean(providerId)?.ToUpperInvariant();
            if (!Required(code, 32) || customerPhone is null || amount <= 0 || !Fits(note, 500)
                || (channel == "MoMo" && !ProviderReference(providerReference)))
                return Invalid<VfitPaymentSubmissionView>("Kiểm tra mã đơn, số điện thoại và thông tin chuyển khoản.");
            var order = await database.VfitOrders.SingleOrDefaultAsync(row => row.OrderCode == code && row.CustomerPhone == customerPhone, cancellationToken);
            if (order is null) return Missing<VfitPaymentSubmissionView>();
            var transferMemo = TransferMemo(order);
            if (order.PaymentMethod != channel || order.GrandTotal != amount || (channel == "BankVietQr" && transferMemo != Clean(memo)))
                return Conflict<VfitPaymentSubmissionView>("Phương thức, số tiền hoặc nội dung chuyển khoản không khớp với đơn hàng.");
            var existing = await database.VfitPaymentTransactions.AsNoTracking()
                .SingleOrDefaultAsync(row => row.OrderId == order.Id && (row.Status == "PendingVerify" || row.Status == "Verified"), cancellationToken);
            if (existing is not null)
            {
                if (existing.Channel != channel || (channel == "MoMo" && existing.ProviderTransId != providerReference))
                    return Conflict<VfitPaymentSubmissionView>("Đã có xác nhận thanh toán cho đơn hàng.");
                return new VfitPaymentSubmissionView(existing.TransactionCode, existing.Status, order.PaymentStatus, await IssuedBillNumberAsync(order.Id, cancellationToken));
            }

            var config = await ReadPaymentConfigAsync(cancellationToken);
            if (!CanConfirm(order) || !ChannelEnabled(config, channel) || config.IsDemo != order.IsDemo
                || (expectedConfigRevision.HasValue && expectedConfigRevision != config.Revision)
                || (channel == "BankVietQr" && bankCode != config.BankCode))
                return Conflict<VfitPaymentSubmissionView>("Đơn hoặc tài khoản nhận đã thay đổi. Liên hệ cửa hàng để được hỗ trợ.");

            var now = DateTime.UtcNow;
            var payment = Own(new VfitPaymentTransaction
            {
                TransactionCode = Code("PAY", now), OrderId = order.Id, OrderCode = order.OrderCode,
                Channel = channel, ProviderName = channel == "MoMo" ? config.MomoPartnerName ?? "MoMo" : config.BankName ?? config.BankCode!,
                DestinationAccount = channel == "MoMo" ? config.MomoPhone! : config.BankAccountNumber!,
                Amount = order.GrandTotal, TransferMemo = transferMemo!, ProviderTransId = providerReference,
                CustomerPhone = customerPhone, Note = Clean(note), CreatedAtUtc = now,
            });
            database.VfitPaymentTransactions.Add(payment);
            if (order.OrderStatus != "Cancelled") order.HoldUntilUtc = null;
            order.PaymentStatus = "PendingVerify";
            order.Revision++;
            var bill = await FindIssuedBillAsync(order.Id, cancellationToken);
            if (bill is not null) UpdateBillPayment(bill, order);
            return new VfitPaymentSubmissionView(payment.TransactionCode, payment.Status, order.PaymentStatus, bill?.BillNumber);
        }, cancellationToken, requireAdmin: false);

    public Task<Result<VfitPaymentView>> VerifyPaymentAsync(Guid id, VfitVerifyPaymentInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitPaymentView>(async () =>
        {
            if (!Fits(input.StaffNote, 500) || (!input.IsVerified && !Required(input.StaffNote, 500)))
                return Invalid<VfitPaymentView>("Nhập lý do khi từ chối giao dịch.");
            var row = await database.VfitPaymentTransactions.SingleOrDefaultAsync(payment => payment.Id == id, cancellationToken);
            if (row is null) return Missing<VfitPaymentView>();
            if (row.Revision != input.ExpectedRevision || row.Status != "PendingVerify") return Conflict<VfitPaymentView>();
            var order = await database.VfitOrders.Include(item => item.Items).SingleAsync(item => item.Id == row.OrderId, cancellationToken);
            if (order.PaymentStatus != "PendingVerify" || order.GrandTotal != row.Amount || order.PaymentMethod != row.Channel)
                return Conflict<VfitPaymentView>("Đơn hàng không còn ở trạng thái chờ đối soát.");

            var now = DateTime.UtcNow;
            var bill = await FindIssuedBillAsync(order.Id, cancellationToken);
            if (!input.IsVerified)
            {
                Reject(row, input.StaffNote, now);
                order.PaymentStatus = "Failed";
                if (order.OrderStatus != "Cancelled") order.HoldUntilUtc = now.AddMinutes(HoldMinutes);
                if (bill is not null) UpdateBillPayment(bill, order);
            }
            else
            {
                var reference = Clean(input.ProviderTransId)?.ToUpperInvariant() ?? row.ProviderTransId;
                if (!ProviderReference(reference)) return Invalid<VfitPaymentView>("Nhập mã giao dịch hoặc mã bút toán từ phía nhận tiền.");
                if (await database.VfitPaymentTransactions.AsNoTracking().AnyAsync(payment => payment.Id != id && payment.Channel == row.Channel
                    && payment.ProviderTransId == reference && payment.Status != "Rejected", cancellationToken))
                    return Conflict<VfitPaymentView>("Mã giao dịch đã được sử dụng.");
                row.Status = "Verified";
                row.ProviderTransId = reference;
                row.VerifiedByUserId = actor.UserId;
                row.VerifiedAtUtc = now;
                row.StaffNote = Clean(input.StaffNote);
                row.Revision++;
                MarkPaid(order, now);
                if (order.OrderStatus == "Cancelled")
                {
                    // A late transfer must never re-reserve inventory or issue a new bill.
                    order.PaymentStatus = "RefundPending";
                    foreach (var receipt in await database.VfitBills.Where(b => b.OrderId == order.Id).ToListAsync(cancellationToken))
                        UpdateBillPayment(receipt, order);
                }
                else await EnsureBillAsync(order, bill, now, cancellationToken, row);
            }
            order.Revision++;
            return PaymentView(row);
        }, cancellationToken);
    #endregion

    #region Payment rules and mappings
    private void Reject(VfitPaymentTransaction row, string? note, DateTime now)
    {
        row.Status = "Rejected";
        row.StaffNote = Clean(note);
        row.VerifiedByUserId = actor.UserId;
        row.VerifiedAtUtc = now;
        row.Revision++;
    }

    private async Task<VfitStorePaymentConfig> ReadPaymentConfigAsync(CancellationToken cancellationToken) =>
        await database.VfitStorePaymentConfigs.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
        ?? new VfitStorePaymentConfig { StoreName = "VirtualFit", Revision = 0 };

    private static bool ChannelEnabled(VfitStorePaymentConfig config, string channel) => channel switch
    {
        "Cod" => true,
        "MoMo" => config.MomoEnabled && config.MomoPhone is not null,
        "BankVietQr" => config.BankEnabled && Banks.Contains(config.BankCode) && config.BankAccountNumber is not null,
        _ => false,
    };

    private static bool MomoLink(string link)
    {
        var expanded = link.Replace("{amount}", "1000", StringComparison.Ordinal).Replace("{memo}", "VF", StringComparison.Ordinal);
        return Https(expanded) && !expanded.Contains('{') && !expanded.Contains('}')
            && new Uri(expanded).Host is "momo.vn" or "payment.momo.vn" or "me.momo.vn" or "pay.momo.vn" or "momoapp.page.link";
    }

    private static bool ProviderReference(string? value) => Required(value, 80) && Matches(value, "^[A-Z0-9][A-Z0-9_.-]*$");

    private static VfitPaymentConfigView ConfigView(VfitStorePaymentConfig row) => new(row.StoreName, row.Hotline, row.Address, row.MomoEnabled,
        row.MomoPartnerName, row.MomoPhone, row.MomoQrImageUrl, row.MomoPayLinkTemplate, row.BankEnabled, row.BankCode, row.BankName,
        row.BankAccountNumber, row.BankAccountName, row.BankBranch, row.IsDemo, row.Revision);

    private static VfitPaymentView PaymentView(VfitPaymentTransaction row) => new(row.Id, row.TransactionCode, row.OrderId, row.OrderCode, row.BillId,
        row.Channel, row.ProviderName, row.DestinationAccount, row.Amount, row.TransferMemo, row.ProviderTransId, row.CustomerPhone, row.Note,
        row.Status, row.StaffNote, row.VerifiedByUserId, row.CreatedAtUtc, row.VerifiedAtUtc, row.Revision);
    #endregion
}
