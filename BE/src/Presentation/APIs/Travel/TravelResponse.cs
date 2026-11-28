namespace OnePortal.Presentation.APIs.Travel;

using Microsoft.AspNetCore.Http;
using OnePortal.Contract.Abstractions.Shared;

internal static class TravelResponse
{
    public static IResult From(Result<object> result, HttpContext context)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (result.IsSuccess) return Results.Json(result);
        var status = result.Error.Code.Split('.').Last() switch
        {
            "NotFound" => StatusCodes.Status404NotFound,
            "Forbidden" => StatusCodes.Status403Forbidden,
            "Conflict" => StatusCodes.Status409Conflict,
            "Unavailable" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest,
        };
        return Results.Json(new { error = result.Error }, statusCode: status);
    }
}
