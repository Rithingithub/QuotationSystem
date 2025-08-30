using System.Security.Claims;
using QuotationSystem.Models;

namespace QuotationSystem.Services
{
    public interface IJwtService
    {
        string GenerateToken(User user);
        ClaimsPrincipal? ValidateToken(string token);
    }
}