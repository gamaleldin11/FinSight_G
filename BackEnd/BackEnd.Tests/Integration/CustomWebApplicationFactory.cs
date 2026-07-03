using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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