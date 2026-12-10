using EventBooking.Business.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Middleware;

/// <summary>
/// Turns every exception into a ProblemDetails response. Business exceptions carry a message
/// that is safe to show; anything else becomes a 500 with a generic message and is logged.
/// The response always includes a traceId that matches the log entry.
/// </summary>
public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499; // client closed the request; nobody is listening
            return true;
        }

        var (status, title) = exception switch
        {
            BusinessRuleException => (StatusCodes.Status400BadRequest, "The request breaks a business rule."),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized."),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden."),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found."),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict."),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong."),
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("{Status} for {Method} {Path}: {Message}",
                status, context.Request.Method, context.Request.Path, exception.Message);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = exception is BusinessException
                    ? exception.Message
                    : "An unexpected error occurred. Please try again later.",
            },
        });
    }
}
