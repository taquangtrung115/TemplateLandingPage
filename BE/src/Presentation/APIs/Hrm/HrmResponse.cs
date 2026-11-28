namespace OnePortal.Presentation.APIs.Hrm;

using Microsoft.AspNetCore.Http;
using OnePortal.Contract.Abstractions.Shared;

internal static class HrmResponse
{
    public static IResult From<T>(Result<T> result, HttpContext context, int statusCode = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (result.IsSuccess) return Results.Json(result, statusCode: statusCode);
        if (result is IValidationResult validation) return Results.BadRequest(new { errors = validation.Errors });
        return Results.Json(new { error = result.Error }, statusCode: result.Error.Code switch
        {
            "Hrm.NotFound" => StatusCodes.Status404NotFound,
            "Hrm.Forbidden" => StatusCodes.Status403Forbidden,
            "Hrm.Conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        });
    }
}
