using AuthServer.Infrastructure;
using AuthServer.Models;

namespace AuthServer.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        
        public AuthService(
            IUserRepository userRepository,
            IPasswordHasher passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }
        
        public async Task<AuthResult> RegisterAsync(string username, string password)
        {
            try
            {
                if (await _userRepository.UsernameExistsAsync(username))
                    return new AuthResult.UsernameExists();
                
                var (hash, salt) = _passwordHasher.CreateHash(password);
                int userId = await _userRepository.CreateUserAsync(username, hash, salt);
                
                return new AuthResult.Success(userId);
            }
            catch (Exception ex)
            {
                return new AuthResult.Error($"Registration failed: {ex.Message}");
            }
        }
        
        public async Task<AuthResult> LoginAsync(string username, string password)
        {
            try
            {
                var user = await _userRepository.GetUserByUsernameAsync(username);
                if (user == null)
                    return new AuthResult.InvalidCredentials();
                
                if (!_passwordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
                    return new AuthResult.InvalidCredentials();
                
                return new AuthResult.Success(user.Id);
            }
            catch (Exception ex)
            {
                return new AuthResult.Error($"Login failed: {ex.Message}");
            }
        }
        
        public async Task<TokenValidationResult> ValidateTokenAsync(string token)
        {
            // Token validation is handled by TokenService directly
            // This method exists for interface consistency
            return await Task.FromResult(new TokenValidationResult(false));
        }
    }
}