namespace OnePortal.Presentation.APIs.Restaurant;

using Microsoft.AspNetCore.Http;
using OnePortal.Contract.Abstractions.Shared;

internal static class RestaurantResponse
{
    public static IResult From<T>(Result<T> result, HttpContext context, int status = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        if (result.IsSuccess) return Results.Json(result, statusCode: status);
        if (result is IValidationResult validation) return Results.BadRequest(new { errors = validation.Errors });

        var errorStatus = result.Error.Code switch
        {
            "Restaurant.NotFound" => StatusCodes.Status404NotFound,
            "Restaurant.Conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
        return Results.Json(new { error = result.Error }, statusCode: errorStatus);
    }
}
