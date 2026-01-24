using LiteNetLib;
using MessagePack;
using SharedLibrary;

namespace GameServer.Network
{
    public class WorldHandler
    {
        private readonly IPacketManager _packetManager;
        private readonly IPlayerManager _playerManager;
        private readonly IPacketSender _packetSender;
        
        public WorldHandler(
            IPacketManager packetManager,
            IPlayerManager playerManager,
            IPacketSender packetSender)
        {
            _packetManager = packetManager;
            _playerManager = playerManager;
            _packetSender = packetSender;
            
            RegisterHandlers();
        }
        
        private void RegisterHandlers()
        {
            _packetManager.Register(PacketType.PlayerJoined, HandlePlayerJoined);
            // Register more packet handlers here
        }
        
        private void HandlePlayerJoined(NetPeer peer, byte[] payload)
        {
            try
            {
                // Skip first byte (packet type)
                if (payload.Length < 2) 
                {
                    Console.WriteLine("PlayerJoined packet too short");
                    return;
                }
                
                byte[] packetData = new byte[payload.Length - 1];
                Array.Copy(payload, 1, packetData, 0, packetData.Length);
                
                var packet = MessagePackSerializer.Deserialize<PlayerJoinedPacket>(packetData);
                Console.WriteLine($"PLAYER JOINED | ID={packet.PlayerId}");
                
                // Handle player joined logic here
                // For example, send existing players to the new player
                // Or update world state
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling PlayerJoined packet: {ex.Message}");
            }
        }
    }
}