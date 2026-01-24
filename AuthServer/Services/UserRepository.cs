using AuthServer.Infrastructure;
using AuthServer.Models;
using MySql.Data.MySqlClient;

namespace AuthServer.Services
{
    public class UserRepository : IUserRepository
    {
        private readonly IDatabaseConnectionFactory _connectionFactory;
        
        public UserRepository(IDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }
        
        public async Task<User?> GetUserByUsernameAsync(string username, CancellationToken ct = default)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync(ct);
            
            var command = new MySqlCommand(
                "SELECT id, username, password_hash, password_salt, created_at " +
                "FROM users WHERE username = @username", 
                connection);
            
            command.Parameters.AddWithValue("@username", username);
            
            await using var reader = await command.ExecuteReaderAsync(ct);
            
            if (!await reader.ReadAsync(ct))
                return null;
            
            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Username = reader.GetString(reader.GetOrdinal("username")),
                PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
                PasswordSalt = reader.GetString(reader.GetOrdinal("password_salt")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
            };
        }
        
        public async Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync(ct);
            
            var command = new MySqlCommand(
                "SELECT COUNT(*) FROM users WHERE username = @username", 
                connection);
            
            command.Parameters.AddWithValue("@username", username);
            
            var count = Convert.ToInt64(await command.ExecuteScalarAsync(ct));
            return count > 0;
        }
        
        public async Task<int> CreateUserAsync(string username, string passwordHash, string passwordSalt, 
            CancellationToken ct = default)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync(ct);
            
            var command = new MySqlCommand(
                @"INSERT INTO users (username, password_hash, password_salt, created_at) 
                  VALUES (@username, @hash, @salt, NOW());
                  SELECT LAST_INSERT_ID();", 
                connection);
            
            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@hash", passwordHash);
            command.Parameters.AddWithValue("@salt", passwordSalt);
            
            var result = await command.ExecuteScalarAsync(ct);
            return Convert.ToInt32(result);
        }
    }
}