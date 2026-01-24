using LiteNetLib;
using GameServer.Models;

namespace GameServer.Network
{
    public class PlayerManager : IPlayerManager
    {
        private readonly Dictionary<int, PlayerSession> _sessionsById;
        private readonly Dictionary<int, PlayerSession> _sessionsByPeerId;
        private readonly object _lock = new object();
        private int _nextPlayerId = 1;
        
        public PlayerManager()
        {
            _sessionsById = new Dictionary<int, PlayerSession>();
            _sessionsByPeerId = new Dictionary<int, PlayerSession>();
        }
        
        public PlayerSession CreateSession(NetPeer peer, int userId)
        {
            lock (_lock)
            {
                // Use provided userId (from auth server)
                int playerId = userId;
                
                var session = new PlayerSession(playerId, peer);
                
                _sessionsById[playerId] = session;
                _sessionsByPeerId[peer.Id] = session;
                
                return session;
            }
        }
        
        public PlayerSession? GetSession(int playerId)
        {
            lock (_lock)
            {
                return _sessionsById.GetValueOrDefault(playerId);
            }
        }
        
        public PlayerSession? GetSession(NetPeer peer)
        {
            lock (_lock)
            {
                return _sessionsByPeerId.GetValueOrDefault(peer.Id);
            }
        }
        
        public IEnumerable<PlayerSession> GetAllSessions()
        {
            lock (_lock)
            {
                return _sessionsById.Values.ToList();
            }
        }
        
        public void RemoveSession(int playerId)
        {
            lock (_lock)
            {
                if (_sessionsById.TryGetValue(playerId, out var session))
                {
                    _sessionsById.Remove(playerId);
                    _sessionsByPeerId.Remove(session.Peer.Id);
                    Console.WriteLine($"Removed session for player {playerId}");
                }
            }
        }
        
        public void RemoveSession(NetPeer peer)
        {
            lock (_lock)
            {
                if (_sessionsByPeerId.TryGetValue(peer.Id, out var session))
                {
                    _sessionsById.Remove(session.PlayerId);
                    _sessionsByPeerId.Remove(peer.Id);
                    Console.WriteLine($"Removed session for peer {peer.Id}");
                }
            }
        }
        
        public int GetPlayerCount()
        {
            lock (_lock)
            {
                return _sessionsById.Count;
            }
        }
    }
}