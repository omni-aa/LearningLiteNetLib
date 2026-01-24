namespace AuthServer.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(string username, string password);
        Task<AuthResult> LoginAsync(string username, string password);
        Task<TokenValidationResult> ValidateTokenAsync(string token);
    }
    
    public abstract record AuthResult
    {
        public record Success(int UserId) : AuthResult;
        public record UsernameExists : AuthResult;
        public record InvalidCredentials : AuthResult;
        public record Error(string Message) : AuthResult;
    }
    
    public record TokenValidationResult(bool Valid, int? UserId = null);
}