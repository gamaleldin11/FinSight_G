using Google.Apis.Auth;

namespace BackEnd.Services
{
    /// <summary>
    /// Validates Google ID tokens using the Google.Apis.Auth library.
    /// The token is issued by Google's GSI (Google Sign-In) client-side library
    /// and must be verified server-side against the configured Client ID.
    /// </summary>
    public class GoogleAuthService : IGoogleAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<GoogleAuthService> _logger;

        public GoogleAuthService(IConfiguration configuration, ILogger<GoogleAuthService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<GoogleJsonWebSignature.Payload?> ValidateGoogleTokenAsync(string idToken)
        {
            try
            {
                var clientId = _configuration["Google:ClientId"];
                if (string.IsNullOrEmpty(clientId))
                {
                    _logger.LogError("Google ClientId is not configured in appsettings.json");
                    return null;
                }

                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { clientId }
                };

                var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
                return payload;
            }
            catch (InvalidJwtException ex)
            {
                _logger.LogWarning("Invalid Google JWT token: {Message}", ex.Message);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected error validating Google token: {Message}", ex.Message);
                return null;
            }
        }
    }
}
