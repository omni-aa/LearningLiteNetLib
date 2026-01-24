using LiteNetLib;
using System.Threading.Channels;
using GameServer.Models;
using Shared;
using SharedLibrary;

namespace GameServer.Network
{
    public class NetworkManager : INetworkManager
    {
        private readonly EventBasedNetListener _listener;
        private readonly NetManager _server;
        private readonly IPacketManager _packetManager;
        private readonly IPlayerManager _playerManager;
        private readonly Channel<NetworkMessage> _messageQueue;
        private readonly Task[] _workerTasks;
        private readonly CancellationTokenSource _cts;
        private readonly int _workerCount;
        private bool _isRunning;
        
        public NetworkManager(
            IPlayerManager playerManager,
            IPacketManager packetManager,  // ← ADDED THIS PARAMETER!
            int workerCount = 0)
        {
            Console.WriteLine($"=== NetworkManager Constructor ===");
            Console.WriteLine($"PacketManager instance: {packetManager.GetHashCode()}");
            
            _playerManager = playerManager;
            _packetManager = packetManager;  // ← Use injected PacketManager!
            _workerCount = workerCount > 0 ? workerCount : Environment.ProcessorCount;
            
            _listener = new EventBasedNetListener();
            _server = new NetManager(_listener);
            _cts = new CancellationTokenSource();
            _messageQueue = Channel.CreateUnbounded<NetworkMessage>(new UnboundedChannelOptions
            {
                SingleWriter = false,
                SingleReader = false
            });
            
            _workerTasks = new Task[_workerCount];
            
            SetupEventHandlers();
        }
        
        private void SetupEventHandlers()
        {
            _listener.ConnectionRequestEvent += OnConnectionRequest;
            _listener.NetworkReceiveEvent += OnNetworkReceive;
            _listener.PeerConnectedEvent += OnPeerConnected;
            _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        }
        
        public void Start(int port)
        {
            if (_isRunning)
                return;
                
            _server.Start(port);
            _isRunning = true;
            
            Console.WriteLine($"GameServer started on port {port}");
            Console.WriteLine($"Starting {_workerCount} network workers...");
            
            // Start network workers
            for (int i = 0; i < _workerCount; i++)
            {
                _workerTasks[i] = Task.Run(() => ProcessMessagesAsync(_cts.Token));
            }
            
            // Start polling in background
            _ = Task.Run(() => PollNetworkAsync(_cts.Token));
        }
        
        private async Task PollNetworkAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _isRunning)
            {
                try
                {
                    _server.PollEvents();
                    await Task.Delay(1, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Network polling error: {ex.Message}");
                    await Task.Delay(100, ct);
                }
            }
        }
        
        private async Task ProcessMessagesAsync(CancellationToken ct)
        {
            await foreach (var message in _messageQueue.Reader.ReadAllAsync(ct))
            {
                try
                {
                    await ProcessMessageAsync(message);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Console.WriteLine($"Error processing network message: {ex.Message}");
                }
            }
        }
        
        private async Task ProcessMessageAsync(NetworkMessage message)
        {
            try
            {
                Console.WriteLine($"=== Processing {message.Data.Length} bytes from peer {message.Peer.Id} ===");
                
                if (message.Data.Length < 32)
                {
                    Console.WriteLine($"Packet too short from peer {message.Peer.Id}");
                    message.Peer.Disconnect();
                    return;
                }
                
                byte[] hmac = new byte[32];
                byte[] encrypted = new byte[message.Data.Length - 32];
                Array.Copy(message.Data, 0, hmac, 0, 32);
                Array.Copy(message.Data, 32, encrypted, 0, encrypted.Length);
                
                Console.WriteLine($"HMAC (first 8): {BitConverter.ToString(hmac, 0, 8).Replace("-", " ")}...");
                Console.WriteLine($"Encrypted length: {encrypted.Length}");
                
                if (!PacketSecurity.Verify(encrypted, hmac))
                {
                    Console.WriteLine($"HMAC verification failed from peer {message.Peer.Id}");
                    message.Peer.Disconnect();
                    return;
                }
                
                Console.WriteLine("HMAC verification PASSED");
                
                // Decrypt
                byte[] decrypted = PacketSecurity.Decrypt(encrypted);
                Console.WriteLine($"Decrypted length: {decrypted.Length}");
                
                if (decrypted.Length > 0)
                {
                    byte packetTypeByte = decrypted[0];
                    Console.WriteLine($"First byte (packet type): {packetTypeByte}");
                    
                    // Show raw bytes for debugging
                    Console.WriteLine($"First 16 bytes decrypted: {BitConverter.ToString(decrypted, 0, Math.Min(16, decrypted.Length)).Replace("-", " ")}");
                    
                    if (Enum.IsDefined(typeof(PacketType), packetTypeByte))
                    {
                        var packetType = (PacketType)packetTypeByte;
                        Console.WriteLine($"Packet type: {packetType}");
                        
                        // Check if handler exists
                        if (_packetManager.HasHandler(packetType))
                        {
                            Console.WriteLine($"✓ Handler FOUND for {packetType}");
                        }
                        else
                        {
                            Console.WriteLine($"✗ NO handler for {packetType}");
                        }
                        
                        // Handle the packet
                        _packetManager.HandlePacket(packetType, message.Peer, decrypted);
                    }
                    else
                    {
                        Console.WriteLine($"Unknown packet type byte: {packetTypeByte}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in message processing: {ex.Message}\n{ex.StackTrace}");
                message.Peer.Disconnect();
            }
        }
        
        private void OnConnectionRequest(ConnectionRequest request)
        {
            try
            {
                if (_server.ConnectedPeersCount < 1000)
                {
                    request.AcceptIfKey("MMO_KEY");
                    Console.WriteLine($"Connection request accepted from {request.RemoteEndPoint}");
                }
                else
                {
                    request.Reject();
                    Console.WriteLine($"Connection request rejected from {request.RemoteEndPoint} (server full)");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling connection request: {ex.Message}");
                request.Reject();
            }
        }
        
        private void OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
        {
            try
            {
                byte[] receivedData = reader.GetRemainingBytes();
                reader.Recycle();
                
                var message = new NetworkMessage(peer, receivedData);
                _messageQueue.Writer.TryWrite(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in network receive: {ex.Message}");
                peer.Disconnect();
            }
        }
        
        private void OnPeerConnected(NetPeer peer)
        {
            Console.WriteLine($"Peer connected: {peer.Id} ({peer})");
        }
        
        private void OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Console.WriteLine($"Peer disconnected: {peer.Id} - {disconnectInfo.Reason}");
            
            // Clean up player session
            _playerManager.RemoveSession(peer);
        }
        
        public void Stop()
        {
            if (!_isRunning)
                return;
                
            _cts.Cancel();
            _isRunning = false;
            
            try
            {
                Task.WaitAll(_workerTasks, TimeSpan.FromSeconds(5));
            }
            catch
            {
                // Ignore timeout during shutdown
            }
            
            _server.Stop();
            Console.WriteLine("GameServer stopped");
        }
        
        public async Task StopAsync()
        {
            if (!_isRunning)
                return;
                
            _cts.Cancel();
            _isRunning = false;
            
            try
            {
                await Task.WhenAll(_workerTasks);
            }
            catch
            {
                // Ignore timeout during shutdown
            }
            
            _server.Stop();
            Console.WriteLine("GameServer stopped");
        }
        
        public void Dispose()
        {
            try
            {
                Stop();
            }
            catch
            {
                // Ignore errors during dispose
            }
            
            _cts.Dispose();
            
            // Check if NetManager implements IDisposable
            if (_server is IDisposable disposable)
            {
                disposable.Dispose();
            }
            else
            {
                _server.Stop(); // Fallback to Stop()
            }
            
            GC.SuppressFinalize(this);
        }
        
        private record NetworkMessage(NetPeer Peer, byte[] Data);
    }
}