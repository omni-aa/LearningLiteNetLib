using LiteNetLib;
using GameServer.Models;
using SharedLibrary;

namespace GameServer.Network
{
    public interface IPacketManager
    {
        void Register(PacketType type, Action<NetPeer, byte[]> handler);
        void Unregister(PacketType type);
        bool HasHandler(PacketType type);
        void HandlePacket(PacketType type, NetPeer peer, byte[] payload);
    }
    
    public interface IPlayerManager
    {
        PlayerSession CreateSession(NetPeer peer, int userId);
        PlayerSession? GetSession(int playerId);
        PlayerSession? GetSession(NetPeer peer);
        IEnumerable<PlayerSession> GetAllSessions();
        void RemoveSession(int playerId);
        void RemoveSession(NetPeer peer);
    }
    
    public interface IPacketSender
    {
        void Send(NetPeer peer, PacketType type, object packet);
        void Broadcast(PacketType type, object packet, IEnumerable<PlayerSession> sessions);
        void BroadcastToAll(PacketType type, object packet);
    }
    
    public interface IAuthClient : IDisposable
    {
        Task<TokenValidationResult> ValidateTokenAsync(string token, CancellationToken ct = default);
    }
    
    public interface ITokenCache
    {
        bool TryGet(string token, out int userId);
        void Set(string token, int userId, int ttlSeconds = 300);
        void Remove(string token);
        void Clear();
    }
    
    public interface INetworkManager : IDisposable
    {
        void Start(int port);
        void Stop();
        Task StopAsync();
    }
    
    public interface IAuthHandler : IDisposable
    {
        Task InitializeAsync();
        Task ShutdownAsync();
    }
}