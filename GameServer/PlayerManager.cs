using LiteNetLib;
using System.Collections.Generic;

public class PlayerManager
{
    private readonly Dictionary<NetPeer, PlayerSession> _sessions = new();
    
    // Remove the old _nextPlayerId, we now use real userId
    // private int _nextPlayerId = 1;

    // ✅ Updated CreateSession
    public PlayerSession CreateSession(NetPeer peer, int userId)
    {
        var session = new PlayerSession(userId, peer);
        _sessions[peer] = session;
        return session;
    }

    public bool RemoveSession(NetPeer peer, out PlayerSession session)
    {
        return _sessions.Remove(peer, out session);
    }

    public IEnumerable<PlayerSession> GetAllSessions() => _sessions.Values;
}