using GameServer.Network;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SharedLibrary;

class Program
{
    static async Task Main(string[] args)
    {
        Console.Title = "MMO GameServer";
        
        using var host = CreateHostBuilder(args).Build();
        
        try
        {
            await host.RunAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Fatal error: {ex.Message}");
        }
    }
    
    static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                Console.WriteLine("=== Configuring Services ===");
                
                // Network infrastructure
                services.AddSingleton<IPlayerManager, PlayerManager>();
                services.AddSingleton<IPacketSender, PacketSender>();
                services.AddSingleton<ITokenCache, TokenCache>();
                services.AddSingleton<IAuthClient>(provider =>
                    new AuthClient("http://127.0.0.1:8080"));
                
                // Packet manager - SINGLE instance shared by ALL
                Console.WriteLine("Registering PacketManager...");
                services.AddSingleton<IPacketManager, PacketManager>();
                
                // Handlers
                Console.WriteLine("Registering AuthHandler...");
                services.AddSingleton<AuthHandler>();
                services.AddSingleton<IAuthHandler>(provider => 
                    provider.GetRequiredService<AuthHandler>());
                
                Console.WriteLine("Registering WorldHandler...");
                services.AddSingleton<WorldHandler>();
                
                // Network manager - NOW requires IPacketManager
                Console.WriteLine("Registering NetworkManager...");
                services.AddSingleton<INetworkManager, NetworkManager>();
                
                // Background service to run the server
                services.AddHostedService<GameServerService>();
                
                Console.WriteLine("=== All services configured ===");
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddConsole();
                logging.SetMinimumLevel(LogLevel.Information);
            });
}

public class GameServerService : IHostedService
{
    private readonly INetworkManager _networkManager;
    private readonly AuthHandler _authHandler;
    private readonly WorldHandler _worldHandler;
    private readonly ILogger<GameServerService> _logger;
    private readonly IHostApplicationLifetime _appLifetime;
    private readonly IServiceProvider _serviceProvider;
    
    public GameServerService(
        INetworkManager networkManager,
        AuthHandler authHandler,
        WorldHandler worldHandler,
        ILogger<GameServerService> logger,
        IHostApplicationLifetime appLifetime,
        IServiceProvider serviceProvider)  // Add IServiceProvider
    {
        _networkManager = networkManager;
        _authHandler = authHandler;
        _worldHandler = worldHandler;
        _logger = logger;
        _appLifetime = appLifetime;
        _serviceProvider = serviceProvider;
    }
    
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Starting GameServer...");
            
            // DEBUG: Verify all instances are created
            Console.WriteLine("=== Verifying DI instances ===");
            
            // Get PacketManager to check
            var packetManager = _serviceProvider.GetRequiredService<IPacketManager>();
            Console.WriteLine($"PacketManager instance: {packetManager.GetHashCode()}");
            
            // Force initialization to ensure handlers are registered
            Console.WriteLine("Forcing handler initialization...");
            var authHandlerInstance = _authHandler;  // This triggers constructor
            var worldHandlerInstance = _worldHandler;  // This triggers constructor
            
            // Check if Auth handler is registered
            Console.WriteLine($"Auth handler registered: {packetManager.HasHandler(PacketType.Auth)}");
            Console.WriteLine($"PlayerJoined handler registered: {packetManager.HasHandler(PacketType.PlayerJoined)}");
            
            // Initialize auth handler workers
            await _authHandler.InitializeAsync();
            
            // Start network manager
            int port = 9050;
            _networkManager.Start(port);
            
            _logger.LogInformation("GameServer started on port {Port}", port);
            _logger.LogInformation("Press Ctrl+C to stop the server");
            
            // Handle graceful shutdown
            _appLifetime.ApplicationStopping.Register(OnShutdown);
            
            // Keep the service running
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            // Expected when shutting down
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start GameServer");
            throw;
        }
    }
    
    private async void OnShutdown()
    {
        _logger.LogInformation("Shutting down GameServer...");
        
        try
        {
            await _authHandler.ShutdownAsync();
            await _networkManager.StopAsync();
            
            _logger.LogInformation("GameServer stopped gracefully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during shutdown");
        }
    }
    
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping GameServer service...");
        
        try
        {
            await _authHandler.ShutdownAsync();
            await _networkManager.StopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during stop");
        }
    }
}