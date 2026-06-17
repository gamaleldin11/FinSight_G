using BackEnd.DTOs.Queries;
using BackEnd.Models;

namespace BackEnd.Services
{
    public interface ITokenService
    {
        public AuthDTO GenerateToken(ApplicationUser user, IList<string> userRole);
    }
}
