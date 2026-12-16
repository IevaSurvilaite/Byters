using Microsoft.AspNetCore.Diagnostics;

namespace LinkSpace.Api;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    private const string LogMessage = "Unhandled exception while processing {Method} {Path}";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            LogMessage,
            httpContext.Request.Method,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            new ApiErrorResponse(
                ApiErrorCodes.InternalServerError,
                ApiErrorMessages.InternalServerError),
            cancellationToken);

        return true;
    }
}
