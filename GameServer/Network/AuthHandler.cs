using LiteNetLib;
using MessagePack;
using System.Threading.Channels;
using GameServer.Models;
using SharedLibrary;

namespace GameServer.Network
{
    public class AuthHandler : IAuthHandler
    {
        private readonly IPacketManager _packetManager;
        private readonly IPlayerManager _playerManager;
        private readonly IPacketSender _packetSender;
        private readonly IAuthClient _authClient;
        private readonly ITokenCache _tokenCache;
        private readonly Channel<AuthRequest> _authQueue;
        private readonly Task[] _workerTasks;
        private readonly CancellationTokenSource _cts;
        private readonly int _workerCount;
        
        public AuthHandler(
            IPacketManager packetManager,
            IPlayerManager playerManager,
            IPacketSender packetSender,
            IAuthClient authClient,
            ITokenCache tokenCache,
            int workerCount = 4)
        {
            Console.WriteLine("=== AuthHandler Constructor ===");
            
            _packetManager = packetManager;
            _playerManager = playerManager;
            _packetSender = packetSender;
            _authClient = authClient;
            _tokenCache = tokenCache;
            _workerCount = workerCount;
            
            _cts = new CancellationTokenSource();
            _authQueue = Channel.CreateUnbounded<AuthRequest>(new UnboundedChannelOptions
            {
                SingleWriter = false,
                SingleReader = false
            });
            
            _workerTasks = new Task[_workerCount];
            
            RegisterHandlers();
            
            Console.WriteLine("AuthHandler created and registered handlers");
        }
        
        public async Task InitializeAsync()
        {
            Console.WriteLine($"Starting {_workerCount} auth workers...");
            
            for (int i = 0; i < _workerCount; i++)
            {
                _workerTasks[i] = Task.Run(() => ProcessAuthQueueAsync(_cts.Token));
            }
            
            await Task.CompletedTask;
        }
        
        public async Task ShutdownAsync()
        {
            Console.WriteLine("Shutting down auth handler...");
            
            _cts.Cancel();
            _authQueue.Writer.Complete();
            
            try
            {
                await Task.WhenAll(_workerTasks).WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (OperationCanceledException)
            {
                // Expected during shutdown
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during auth handler shutdown: {ex.Message}");
            }
        }
        
        private void RegisterHandlers()
        {
            Console.WriteLine("Registering Auth packet handler...");
            _packetManager.Register(PacketType.Auth, HandleAuth);
        }
        
        private void HandleAuth(NetPeer peer, byte[] payload)
        {
            try
            {
                Console.WriteLine($"=== Auth packet received from peer {peer.Id} ===");
                Console.WriteLine($"Auth payload length: {payload.Length}");
                
                // Skip the PacketType byte (first byte)
                if (payload.Length < 2)  // Need at least: 1 byte type + some data
                {
                    Console.WriteLine($"Auth packet too short from peer {peer.Id}");
                    peer.Disconnect();
                    return;
                }
                
                // Extract just the AuthPacket data (skip first byte)
                byte[] authData = new byte[payload.Length - 1];
                Array.Copy(payload, 1, authData, 0, authData.Length);
                
                Console.WriteLine($"Auth data length: {authData.Length}");
                
                // Show raw bytes for debugging
                if (authData.Length > 0)
                {
                    Console.WriteLine($"Auth data (first 16): {BitConverter.ToString(authData, 0, Math.Min(16, authData.Length)).Replace("-", " ")}");
                }
                
                // Now deserialize just the AuthPacket
                var auth = MessagePackSerializer.Deserialize<AuthPacket>(authData);
                
                if (string.IsNullOrEmpty(auth.Token))
                {
                    Console.WriteLine($"Empty token from peer {peer.Id}");
                    peer.Disconnect();
                    return;
                }
                
                Console.WriteLine($"Received auth token: {auth.Token}");
                
                // Queue validation (non-blocking)
                var authRequest = new AuthRequest(peer, auth.Token);
                _ = QueueTokenValidationAsync(authRequest);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing auth packet from peer {peer.Id}: {ex.Message}\n{ex.StackTrace}");
                peer.Disconnect();
            }
        }
        
        private async Task QueueTokenValidationAsync(AuthRequest authRequest)
        {
            try
            {
                await _authQueue.Writer.WriteAsync(authRequest, _cts.Token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error queueing auth request: {ex.Message}");
                authRequest.Peer.Disconnect();
            }
        }
        
        private async Task ProcessAuthQueueAsync(CancellationToken ct)
        {
            await foreach (var authRequest in _authQueue.Reader.ReadAllAsync(ct))
            {
                try
                {
                    await ProcessAuthRequestAsync(authRequest, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Console.WriteLine($"Error processing auth request: {ex.Message}");
                    authRequest.Peer.Disconnect();
                }
            }
        }
        
        private async Task ProcessAuthRequestAsync(AuthRequest authRequest, CancellationToken ct)
        {
            // Check cache first
            if (_tokenCache.TryGet(authRequest.Token, out int cachedUserId))
            {
                Console.WriteLine($"Token from peer {authRequest.Peer.Id} validated from cache");
                CompleteAuthentication(authRequest.Peer, cachedUserId);
                return;
            }
            
            // Validate with auth server
            var validationResult = await _authClient.ValidateTokenAsync(authRequest.Token, ct);
            
            if (!validationResult.Valid || !validationResult.UserId.HasValue)
            {
                Console.WriteLine($"Invalid token from peer {authRequest.Peer.Id}");
                authRequest.Peer.Disconnect();
                return;
            }
            
            // Cache valid token
            _tokenCache.Set(authRequest.Token, validationResult.UserId.Value);
            Console.WriteLine($"Token from peer {authRequest.Peer.Id} validated successfully");
            
            CompleteAuthentication(authRequest.Peer, validationResult.UserId.Value);
        }
        
        private void CompleteAuthentication(NetPeer peer, int userId)
        {
            try
            {
                var session = _playerManager.CreateSession(peer, userId);
                Console.WriteLine($"Player {session.PlayerId} authenticated (peer {peer.Id})");
        
                // Send welcome packets using PacketSender
                _packetSender.Send(peer, PacketType.Welcome, new WelcomePacket
                {
                    PlayerId = session.PlayerId,
                    Message = "Welcome to the world!"
                });
        
                _packetSender.Send(peer, PacketType.MOTD, new MOTDPacket
                {
                    Message = "Iris Xinmei Mckenney Adorablee !!!"
                });
        
                // Notify other players
                var otherSessions = _playerManager.GetAllSessions()
                    .Where(s => s.PlayerId != session.PlayerId)
                    .ToList();
            
                if (otherSessions.Any())
                {
                    _packetSender.Broadcast(PacketType.PlayerJoined, new PlayerJoinedPacket
                    {
                        PlayerId = session.PlayerId
                    }, otherSessions);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error completing authentication: {ex.Message}");
                peer.Disconnect();
            }
        }
        
        public void Dispose()
        {
            _cts?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}