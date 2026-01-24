using LiteNetLib;

namespace GameServer.Models
{
    public class PlayerSession
    {
        public int PlayerId { get; }
        public NetPeer Peer { get; }
        public DateTime ConnectedAt { get; }
        
        public PlayerSession(int playerId, NetPeer peer)
        {
            PlayerId = playerId;
            Peer = peer;
            ConnectedAt = DateTime.UtcNow;
        }
    }
    
    public class AuthRequest
    {
        public NetPeer Peer { get; }
        public string Token { get; }
        public DateTime ReceivedAt { get; }
        
        public AuthRequest(NetPeer peer, string token)
        {
            Peer = peer;
            Token = token;
            ReceivedAt = DateTime.UtcNow;
        }
    }
    
    public record TokenValidationResult(bool Valid, int? UserId = null);
}