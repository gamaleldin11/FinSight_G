using Microsoft.Extensions.Diagnostics.HealthChecks;
using BackEnd.Infrastructure.HealthChecks;

namespace BackEnd.Configurations
{
    public static class HealthCheckExtensions
    {
        public static IServiceCollection AddCustomHealthChecks(this IServiceCollection services, IConfiguration configuration)
        {
            // Register HTTP clients for dependency injection
            services.AddHttpClient<GroqHealthCheck>();

            services.AddHealthChecks()
                // SQL Server
                .AddSqlServer(configuration.GetConnectionString("default") ?? "", name: "Hosted_Database")
                
                // Groq API (Uses real dummy payload)
                .AddCheck<GroqHealthCheck>("Groq_API", failureStatus: HealthStatus.Unhealthy)
                
                // LangFlow Webhooks (Hard ping check)
                .Add(new HealthCheckRegistration(
                    name: "LangFlow_Webhook",
                    instance: new LangFlowHealthCheck(new HttpClient(), configuration["LangFlow:WebhookUrl"]!, configuration["LangFlow:ApiKey"] ?? ""),
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "langflow" }
                ))
                .Add(new HealthCheckRegistration(
                    name: "LangFlow_ScenarioWebhook",
                    instance: new LangFlowHealthCheck(new HttpClient(), configuration["LangFlow:ScenarioWebhookUrl"]!, configuration["LangFlow:ApiKey"] ?? ""),
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "langflow" }
                ))
                .Add(new HealthCheckRegistration(
                    name: "LangFlow_RagChat",
                    instance: new LangFlowHealthCheck(new HttpClient(), configuration["LangFlow:RagChatUrl"]!, configuration["LangFlow:ApiKey"] ?? ""),
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "langflow" }
                ))
                
                // Nixtla API (Checks if reachable)
                .Add(new HealthCheckRegistration(
                    name: "Nixtla_API",
                    instance: new EndpointReachableHealthCheck(new HttpClient(), configuration["ForecastingSettings:BaseUrl"]!),
                    failureStatus: HealthStatus.Unhealthy,
                    tags: new[] { "nixtla" }
                ));

            return services;
        }
    }
}
