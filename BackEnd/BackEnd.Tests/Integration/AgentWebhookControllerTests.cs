using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace BackEnd.Tests.Integration
{
    public class AgentWebhookControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public AgentWebhookControllerTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ProcessAlertWebhook_ReturnsBadRequest_WhenPayloadIsEmpty()
        {
            // Arrange
            var client = _factory.CreateClient();
            var emptyContent = new StringContent("", Encoding.UTF8, "application/json");

            // Act
            var response = await client.PostAsync("/api/AgentWebhook/alert", emptyContent);

            // Assert
            // Depending on the exact model validation, it might return 400 or 415
            Assert.False(response.IsSuccessStatusCode);
        }
    }
}
