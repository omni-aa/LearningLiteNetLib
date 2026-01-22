using LiteNetLib;

public class PlayerSession
{
    public int PlayerId;
    public NetPeer Peer;

    public PlayerSession(int playerId, NetPeer peer)
    {
        PlayerId = playerId;
        Peer = peer;
    }
}