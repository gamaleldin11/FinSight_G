using BackEnd.DTOs.Queries;
using BackEnd.Models;

namespace BackEnd.Services
{
    public interface ITokenService
    {
        /// <summary>Generates a JWT token string and expiry for the given user and roles.</summary>
        AuthDTO GenerateToken(ApplicationUser user, IList<string> userRole);

        /// <summary>
        /// Sets the JWT as a secure, HTTP-only cookie on the response.
        /// This prevents XSS attacks from accessing the token via JavaScript.
        /// </summary>
        void SetJwtCookie(HttpResponse response, AuthDTO tokenData);

        /// <summary>Clears the JWT cookie from the response.</summary>
        void ClearJwtCookie(HttpResponse response);
    }
}
