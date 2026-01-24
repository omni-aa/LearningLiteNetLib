using MySql.Data.MySqlClient;

namespace AuthServer.Infrastructure
{
    public interface IDatabaseConnectionFactory
    {
        Task<MySqlConnection> CreateConnectionAsync(CancellationToken ct = default);
    }
    
    public class DatabaseConnectionFactory : IDatabaseConnectionFactory
    {
        private readonly string _connectionString;
        
        public DatabaseConnectionFactory(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("Default") 
                                ?? throw new InvalidOperationException("Database connection string not configured");
        }
        
        public async Task<MySqlConnection> CreateConnectionAsync(CancellationToken ct = default)
        {
            var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            return connection;
        }
    }
}