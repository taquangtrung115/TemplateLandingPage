namespace OnePortal.Presentation.APIs.VirtualFit;

using Microsoft.AspNetCore.Http;
using OnePortal.Contract.Abstractions.Shared;

internal static class VirtualFitResponse
{
    public static IResult From<T>(Result<T> result, HttpContext context, int status = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (result.IsSuccess) return Results.Json(result, statusCode: status);
        if (result is IValidationResult validation) return Results.BadRequest(new { errors = validation.Errors });
        var code = result.Error.Code.Split('.').Last() switch
        {
            "Forbidden" => StatusCodes.Status403Forbidden,
            "NotFound" => StatusCodes.Status404NotFound,
            "Conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return Results.Json(new { error = result.Error }, statusCode: code);
    }
}
