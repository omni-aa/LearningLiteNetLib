using System.Collections.Generic;
using LiteNetLib;

public class PlayerManager
{
    private readonly Dictionary<NetPeer, PlayerSession> _sessions = new();
    private int _nextPlayerId = 1;

    public PlayerSession CreateSession(NetPeer peer)
    {
        int playerId = _nextPlayerId++;
        var session = new PlayerSession(playerId, peer);
        _sessions[peer] = session;
        return session;
    }

    public bool RemoveSession(NetPeer peer, out PlayerSession session)
    {
        return _sessions.Remove(peer, out session);
    }

    public IEnumerable<PlayerSession> GetAllSessions() => _sessions.Values;
}