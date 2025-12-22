using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Diagnostics;

namespace E_CommerceApplication.WebApi.Middlewares;

public class ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger) : IExceptionHandler
{
    private readonly string _time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception occurred at {}", _time);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        httpContext.Response.ContentType = "application/json";

        await httpContext.Response.WriteAsJsonAsync(
            ApiResponse<string>.Error("An unexpected error occurred", [], _time),
            cancellationToken: cancellationToken);

        return true;
    }
}