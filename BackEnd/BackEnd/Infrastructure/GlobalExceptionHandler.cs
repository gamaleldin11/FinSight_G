using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BackEnd.Infrastructure
{
    /// <summary>
    /// Catches unhandled exceptions, logs the full detail server-side with a correlation id,
    /// and returns a generic ProblemDetails body — no internal exception messages leak to clients.
    /// </summary>
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var correlationId = httpContext.TraceIdentifier;
            _logger.LogError(exception,
                "Unhandled exception processing {Method} {Path}. CorrelationId={CorrelationId}",
                httpContext.Request.Method, httpContext.Request.Path, correlationId);

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = "An internal error occurred while processing your request.",
                Instance = httpContext.Request.Path
            };
            problem.Extensions["correlationId"] = correlationId;

            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }
    }
}
