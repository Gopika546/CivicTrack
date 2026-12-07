
using CivicTrack.Models;

namespace CivicTrack.Services.Interfaces
{
    public interface IJwtService
    {
        Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(
            ApplicationUser user
        );
    }
}
