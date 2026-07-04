using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BackEnd.Infrastructure.Security
{
    /// <summary>
    /// Authenticates service-to-service webhook / agent-tool calls (e.g. from LangFlow)
    /// by requiring an <c>X-Webhook-Secret</c> header equal to the configured
    /// <c>LangFlow:WebhookSecret</c>. These callers have no JWT, so <c>[Authorize]</c>
    /// cannot be used. If the secret is not configured, every call is rejected
    /// (secure by default — set the secret via env var / user-secrets).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class WebhookSecretAttribute : Attribute, IAsyncActionFilter
    {
        public const string HeaderName = "X-Webhook-Secret";

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var services = context.HttpContext.RequestServices;
            var config = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("WebhookSecret");

            var expected = config["LangFlow:WebhookSecret"];
            if (string.IsNullOrEmpty(expected))
            {
                logger.LogError("LangFlow:WebhookSecret is not configured; rejecting webhook call to {Path}.",
                    context.HttpContext.Request.Path);
                context.Result = new ObjectResult(new { error = "Webhook authentication is not configured." })
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
                return;
            }

            if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var provided)
                || !FixedTimeEquals(provided.ToString(), expected))
            {
                logger.LogWarning("Rejected webhook call to {Path}: missing or invalid {Header}.",
                    context.HttpContext.Request.Path, HeaderName);
                context.Result = new UnauthorizedObjectResult(new { error = "Invalid or missing webhook secret." });
                return;
            }

            await next();
        }

        private static bool FixedTimeEquals(string provided, string expected)
        {
            var a = Encoding.UTF8.GetBytes(provided);
            var b = Encoding.UTF8.GetBytes(expected);
            if (a.Length != b.Length) return false;
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
