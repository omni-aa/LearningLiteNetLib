using AuthServer.Models;

namespace AuthServer.Services
{
    public interface IUserRepository
    {
        Task<User?> GetUserByUsernameAsync(string username, CancellationToken ct = default);
        Task<int> CreateUserAsync(string username, string passwordHash, string passwordSalt, CancellationToken ct = default);
        Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    }
}