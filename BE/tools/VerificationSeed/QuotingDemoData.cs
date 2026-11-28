namespace OnePortal.VerificationSeed;

using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Infrastructure.Services.Quoting;
using OnePortal.Persistence;

internal static class QuotingDemoData
{
    private static readonly string[] Services = ["In ấn", "Thiết kế", "Chụp ảnh", "Lắp đặt", "Vận chuyển"];

    internal static async Task AddAsync(ApplicationDbContext context, Guid adminId, CancellationToken cancellationToken)
    {
        var model = await context.QuotationTemplateVersions.AsNoTracking().OrderBy(row => row.Version).FirstAsync(cancellationToken);
        var storage = new LocalStorageService(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Quoting:Storage:LocalPath"] = GetStoragePath(),
        }).Build(), NullLogger<LocalStorageService>.Instance, TenantContext.For(context.CurrentTenantId, "quoting"));
        var now = DateTime.UtcNow;
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            var number = index + 1;
            var code = $"DEMO-{number:00}";
            var title = $"{Services[index % Services.Length]} · Gói {1 + index / Services.Length}";
            var group = QuotingProductGroup.Create(code, title, "Dịch vụ mẫu", index + 1);
            var product = QuotingProduct.Create($"SP-{code}", title, title, "Gói", 350_000 + 100_000 * number, null, group.Name);
            product.AssignGroup(group);
            var customer = QuotingCustomer.Create($"Đơn vị mẫu {number:00}", $"Người liên hệ {number:00}", $"090020{number:0000}",
                $"quoting-{number:00}@example.test", "Văn phòng mẫu, TP. Hồ Chí Minh", null, null);
            var template = QuotationTemplate.Create($"MT-{code}", $"Mẫu báo giá {title}", null, false);
            var version = template.AddNewVersion(model.Title, model.SellerInfoJson, model.SalutationText, model.ColumnsConfigJson,
                model.PaymentTermsJson, model.SignatureConfigJson, null, adminId);
            var quote = Quotation.Create($"BG-{code}", customer.Id, customer.Name, customer.ContactPerson, customer.Phone, customer.Email,
                customer.Address, customer.TaxCode, template.Id, version.Version, now.AddDays(-index), now.AddDays(30 - index), index % 3 * 5, 10, null, adminId);
            quote.SetItems([QuotationItem.Create(quote.Id, product.Id, product.Code, product.Name, product.Description, product.Unit, null,
                group.Name, 1 + index % 4, product.Price, 0, null, 1)], adminId);
            if (index % 3 != 0) quote.ChangeStatus("Sent", adminId, "Đã gửi khách hàng mẫu");
            var fileName = $"BG-{code}.html";
            var contents = Encoding.UTF8.GetBytes($"<!doctype html><html lang=vi><meta charset=utf-8><title>{fileName}</title><h1>{WebUtility.HtmlEncode(quote.QuotationNumber)}</h1><p>{WebUtility.HtmlEncode(title)}</p><p>Tổng cộng {quote.TotalAmount:N0} VND</p></html>");
            using var stream = new MemoryStream(contents, writable: false);
            var (url, provider) = await storage.UploadFileAsync(fileName, "text/html", stream, cancellationToken);
            context.AddRange(group, product, customer, template, quote,
                QuotationFile.Create(quote.Id, fileName, "html", url, contents.Length, provider, adminId),
                QuotingSupportRequest.Create(adminId, customer.Name, customer.Email!, customer.Phone, "Báo giá", "Normal", $"Nhờ xem lại thời hạn của {quote.QuotationNumber}."));
        }
    }

    private static string GetStoragePath()
    {
        var actual = Environment.GetEnvironmentVariable("Quoting__Storage__LocalPath");
        if (!string.IsNullOrWhiteSpace(actual)) return actual;
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        return Path.GetFullPath(Path.Combine(output.FullName, "..", "..", "..", "..", "..", "src", "API", "bin",
            output.Parent!.Name, output.Name, "App_Data", "quotations"));
    }
}
