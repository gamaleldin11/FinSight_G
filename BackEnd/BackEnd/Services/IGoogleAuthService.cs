using Google.Apis.Auth;

namespace BackEnd.Services
{
    public interface IGoogleAuthService
    {
        /// <summary>
        /// Validates a Google ID token and returns the payload with user claims.
        /// Returns null if the token is invalid or expired.
        /// </summary>
        Task<GoogleJsonWebSignature.Payload?> ValidateGoogleTokenAsync(string idToken);
    }
}
