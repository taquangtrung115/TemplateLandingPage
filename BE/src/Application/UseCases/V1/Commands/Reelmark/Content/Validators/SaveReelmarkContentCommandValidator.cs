namespace OnePortal.Application.UseCases.V1.Commands.Reelmark.Content.Validators;

using FluentValidation;
using OnePortal.Contract.Services.V1.Reelmark.Content;
using System.Text.RegularExpressions;

public sealed class SaveReelmarkContentCommandValidator : AbstractValidator<SaveReelmarkContentCommand>
{
    private static readonly string[] ZaloHosts = ["zalo.me", "www.zalo.me", "oa.zalo.me", "chat.zalo.me"];
    private static readonly string[] FacebookHosts = ["facebook.com", "www.facebook.com", "m.facebook.com", "web.facebook.com", "fb.com", "www.fb.com", "fb.me"];

    public SaveReelmarkContentCommandValidator()
    {
        RuleFor(command => command.ExpectedRevision).GreaterThan(0).WithMessage("Tải lại nội dung trước khi lưu.");
        RuleFor(command => command.Recipes).Must(recipes => recipes is { Count: <= 60 }
            && recipes.All(ValidRecipe) && recipes.Select(recipe => recipe.Slug).Distinct().Count() == recipes.Count)
            .WithMessage("Kiểm tra tiêu đề, mã đường dẫn duy nhất và nội dung của mỗi bài viết.");
        RuleFor(command => command.Partners).Must(partners => partners is { Count: <= 30 }
            && partners.All(ValidPartner) && partners.Select(partner => partner.Key).Distinct().Count() == partners.Count)
            .WithMessage("Kiểm tra tên, mã duy nhất và nội dung của mỗi mục hợp tác.");
        RuleFor(command => command.ProductImages).Must(images => images is { Count: <= 2000 }
            && images.All(entry => entry.Key != Guid.Empty && Text(entry.Value, 1000) && IsImageUrl(entry.Value)))
            .WithMessage("Ảnh riêng của sản phẩm cần URL HTTPS hoặc đường dẫn ảnh thuộc website.");
        When(command => command.ContactChannels is not null, () =>
        {
            RuleFor(command => command.ContactChannels!.ZaloUrl).Must(value => IsChannelUrl(value, ZaloHosts))
                .WithMessage("Liên kết Zalo cần URL HTTPS của Zalo.");
            RuleFor(command => command.ContactChannels!.ZaloQrImageUrl)
                .Must(value => string.IsNullOrWhiteSpace(value) || IsHttpsUrl(value.Trim(), out _))
                .WithMessage("Ảnh QR Zalo cần URL ảnh HTTPS hợp lệ.");
            RuleFor(command => command.ContactChannels!.FacebookUrl).Must(value => IsChannelUrl(value, FacebookHosts))
                .WithMessage("Trang Facebook cần URL HTTPS của Facebook.");
        });
    }

    private static bool ValidRecipe(RecipeContent? entry) => entry is not null && Key(entry.Slug) && Text(entry.Title, 200)
        && Text(entry.Category, 100) && Text(entry.Description, 1500) && IsImageUrl(entry.Hero)
        && (entry.Products is null || entry.Products.Count <= 30 && entry.Products.All(value => Text(value, 100)))
        && entry.Content is { Count: <= 50 } && entry.Content.All(block => block is not null && (block.Tag switch
        {
            "h2" or "h3" or "p" => Text(block.Text, 4000) && block.Items is null,
            "ul" or "ol" => block.Items is { Count: > 0 and <= 30 } && block.Items.All(text => Text(text, 500)) && block.Text is null,
            _ => false
        }));

    private static bool ValidPartner(PartnerContent? entry) => entry is not null && Key(entry.Key) && entry.Key.Length <= 40 && Text(entry.Label, 120)
        && Text(entry.Description, 2000) && Text(entry.Button, 120) && IsImageUrl(entry.Image) && (entry.Alt?.Length ?? 0) <= 200
        && entry.Items is { Count: <= 20 } && entry.Items.All(text => Text(text, 300))
        && entry.TitleLines is { Count: > 0 and <= 4 } && entry.TitleLines.All(text => Text(text, 120));

    private static bool Text(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Length <= max;
    private static bool Key(string? key) => Text(key, 100) && Regex.IsMatch(key!, "^[a-z0-9]+(?:-[a-z0-9]+)*$");

    private static bool IsImageUrl(string? value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        if (value.Length > 1000 || value.Any(char.IsControl) || value.Contains('\\')) return false;
        if (value.StartsWith("/assets/images/", StringComparison.Ordinal))
            return !value.Contains('%') && !value.Split('/').Any(part => part is ".." or ".");
        return IsHttpsUrl(value, out _);
    }

    private static bool IsChannelUrl(string? value, IReadOnlyList<string> hosts) => string.IsNullOrWhiteSpace(value)
        || IsHttpsUrl(value.Trim(), out var url) && url!.IsDefaultPort && hosts.Contains(url.Host, StringComparer.OrdinalIgnoreCase);

    private static bool IsHttpsUrl(string value, out Uri? url)
    {
        url = null;
        return value.Length <= 1000 && !value.Any(char.IsControl) && !value.Contains('\\')
            && Uri.TryCreate(value, UriKind.Absolute, out url) && url.Scheme == Uri.UriSchemeHttps
            && url.Host.Length > 0 && string.IsNullOrEmpty(url.UserInfo);
    }
}
