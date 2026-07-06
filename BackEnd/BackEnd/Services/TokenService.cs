using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.IdentityModel.Tokens;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BackEnd.Services
{
    public class TokenService : ITokenService
    {
        public TokenService(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public AuthDTO GenerateToken(ApplicationUser user, IList<string> userRole)
        {
            var jwtSettings = Configuration.GetSection("JwtSettings");
            ////////////////////////////////////////////////////////
            List<Claim> myClaims = new List<Claim>();//payload
            myClaims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id));
            if(user.UserName != null) {
                myClaims.Add(new Claim(ClaimTypes.Name, user.UserName));
            }
            myClaims.Add(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()));//to generate always new token
            foreach (var roleName in userRole)
                myClaims.Add(new Claim(ClaimTypes.Role, roleName));
            // Company scope — read by TenantService to apply global tenant query filters.
            if (user.CompanyId.HasValue)
                myClaims.Add(new Claim(TenantService.CompanyClaim, user.CompanyId.Value.ToString()));
            ///////////////////////////////////////////////////////////////////
            // Signing key must come from configuration (env var / user-secrets). No hardcoded fallback.
            var secretKy = jwtSettings["SecretKey"];
            if (string.IsNullOrEmpty(secretKy))
                throw new InvalidOperationException("JwtSettings:SecretKey is not configured.");
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKy));
            SigningCredentials signingCredential = 
                new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            /////////////////////////////////////////////////////////////////////////
            ///
            string timeinmin = "60";
            if(jwtSettings["ExpirationInMinutes"] != null){
                timeinmin = jwtSettings["ExpirationInMinutes"]!;
            }
            var ExpiresAt = double.Parse(timeinmin);
            var expiretime = DateTime.UtcNow.AddMinutes(ExpiresAt);
            JwtSecurityToken mytoken = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],audience: jwtSettings["Audience"]
                ,expires:expiretime,claims: myClaims,signingCredentials:signingCredential);
            var tokenString = new JwtSecurityTokenHandler().WriteToken(mytoken);
            return new AuthDTO()
            {
                token = tokenString,
                expiresAt = expiretime
            };
        }

        /// <summary>
        /// Sets the JWT as a secure, HTTP-only cookie on the HTTP response.
        /// HttpOnly = true  → JavaScript cannot access the cookie (XSS protection).
        /// Secure   = true  → Cookie is only sent over HTTPS in production.
        /// SameSite = Lax   → Allows navigation-based requests but blocks CSRF from cross-site forms.
        /// </summary>
        public void SetJwtCookie(HttpResponse response, AuthDTO tokenData)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = false, // Set to true in production with HTTPS
                SameSite = SameSiteMode.Lax,
                Expires = tokenData.expiresAt,
                Path = "/"
            };
            response.Cookies.Append("jwt", tokenData.token, cookieOptions);
        }

        /// <summary>
        /// Clears the JWT cookie by setting it to an expired value.
        /// </summary>
        public void ClearJwtCookie(HttpResponse response)
        {
            response.Cookies.Delete("jwt", new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
        }
    }
}
