namespace OnePortal.API.Middlewares;

using System.Text.RegularExpressions;

public sealed class TenantRoutingMiddleware(RequestDelegate next)
{
    public const string SelectionKey = "TenantRouteSelection";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (path.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
        {
            var match = Regex.Match(path, "^/t/([a-z0-9][a-z0-9-]{1,62})/api/v1/([a-z][a-z0-9-]*)(/.*)?$", RegexOptions.CultureInvariant);
            if (!match.Success) { context.Response.StatusCode = 404; return; }
            var key = match.Groups[1].Value; var appKey = match.Groups[2].Value;
            if (!OnePortal.Domain.Entities.Tenancy.TenantDefaults.IsSupportedApplication(appKey)) { context.Response.StatusCode = 404; return; }
            var remainder = match.Groups[3].Value;
            if (remainder.StartsWith("/platform", StringComparison.OrdinalIgnoreCase) || remainder.StartsWith("/portal", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/quoting", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/photoprint", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/restaurant", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/reelmark", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/hrm", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/travel", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/virtualfit", StringComparison.OrdinalIgnoreCase)
                || remainder.StartsWith("/users", StringComparison.OrdinalIgnoreCase)) { context.Response.StatusCode = 404; return; }
            context.Items[SelectionKey] = (key, appKey);
            context.Response.OnStarting(() =>
            {
                var location = context.Response.Headers.Location.ToString();
                var oldPrefix = appKey != "landing" ? $"/api/v1/{appKey}" : "/api/v1";
                if (location.StartsWith(oldPrefix + "/", StringComparison.Ordinal))
                    context.Response.Headers.Location = $"/t/{key}/api/v1/{appKey}" + location[oldPrefix.Length..];
                return Task.CompletedTask;
            });
            var shared = remainder.StartsWith("/auth/", StringComparison.Ordinal) || remainder == "/context" || remainder.StartsWith("/members", StringComparison.Ordinal);
            context.Request.PathBase = $"/t/{key}";
            context.Request.Path = "/api/v1" + (!shared && appKey != "landing" ? $"/{appKey}" : "") + remainder;
        }
        else if (path.Equals("/api/v1/reelmark", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/reelmark/", StringComparison.OrdinalIgnoreCase))
        { context.Response.StatusCode = 404; return; }
        else if (path.Equals("/api/v1/hrm", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/hrm/", StringComparison.OrdinalIgnoreCase))
        { context.Response.StatusCode = 404; return; }
        else if (path.Equals("/api/v1/restaurant", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/restaurant/", StringComparison.OrdinalIgnoreCase))
        { context.Response.StatusCode = 404; return; }
        else if (path.Equals("/api/v1/travel", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/travel/", StringComparison.OrdinalIgnoreCase))
        { context.Response.StatusCode = 404; return; }
        else if (path.StartsWith("/api/v1/quoting", StringComparison.Ordinal)) context.Items[SelectionKey] = ("quoting-default", "quoting");
        else if (path.Equals("/api/v1/photoprint", StringComparison.Ordinal) || path.StartsWith("/api/v1/photoprint/", StringComparison.Ordinal)) context.Items[SelectionKey] = ("photoprint-default", "photoprint");
        else if (path.Equals("/api/v1/virtualfit", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/virtualfit/", StringComparison.OrdinalIgnoreCase)) context.Items[SelectionKey] = ("virtualfit-default", "virtualfit");
        else if ((path == "/api/v1/auth/register" || path == "/api/v1/auth/registration") || (path.StartsWith("/api/v1/", StringComparison.Ordinal) && !path.StartsWith("/api/v1/auth/", StringComparison.Ordinal)
            && !path.StartsWith("/api/v1/platform/", StringComparison.Ordinal)
            && !path.StartsWith("/api/v1/portal/", StringComparison.Ordinal))) context.Items[SelectionKey] = ("landing-default", "landing");
        await next(context);
    }
}
