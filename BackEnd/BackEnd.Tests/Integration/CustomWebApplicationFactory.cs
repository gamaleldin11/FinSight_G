using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using BackEnd.Services;
using BackEnd;

namespace BackEnd.Tests.Integration
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        public Mock<IForecastingService> MockForecastingService { get; } = new();
        public Mock<ILangFlowOrchestratorClient> MockLangFlowClient { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            // Provide the minimal config the app needs to boot for tests (secrets are
            // externalized and blank in appsettings.json). Hangfire and DB startup work are
            // skipped in the "Testing" environment.
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["JwtSettings:SecretKey"] = "integration-test-signing-key-0123456789-abcdefghijklmnop",
                    ["JwtSettings:Issuer"] = "MyApp",
                    ["JwtSettings:Audience"] = "MyAppUsers",
                    ["ConnectionStrings:default"] = "Server=(localdb)\\MSSQLLocalDB;Database=FinSightTest;Trusted_Connection=True;",
                    ["LangFlow:WebhookSecret"] = "test-webhook-secret"
                });
            });

            builder.ConfigureServices(services =>
            {
                // Remove the real external HTTP clients to prevent accidental API calls
                services.RemoveAll(typeof(IForecastingService));
                services.RemoveAll(typeof(ILangFlowOrchestratorClient));

                // Inject the strict Moq objects
                services.AddSingleton(MockForecastingService.Object);
                services.AddSingleton(MockLangFlowClient.Object);
            });
        }
    }
}