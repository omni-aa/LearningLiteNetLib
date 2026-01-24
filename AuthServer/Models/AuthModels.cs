namespace AuthServer.Models
{
    public record AuthRequest(string Username, string Password);
    public record LoginResponse(string Token);
    public record TokenValidationResponse(bool Valid, int? UserId = null);
    
    public class User
    {
        public int Id { get; init; }
        public string Username { get; init; } = "";
        public string PasswordHash { get; init; } = "";
        public string PasswordSalt { get; init; } = "";
        public DateTime CreatedAt { get; init; }
    }
}