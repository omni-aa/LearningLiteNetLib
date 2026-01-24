using LiteNetLib;
using MessagePack;
using GameServer.Models;
using Shared;
using SharedLibrary;

namespace GameServer.Network
{
    public class PacketSender : IPacketSender
    {
        private readonly Dictionary<Type, PacketType> _packetTypeMap;
        
        public PacketSender()
        {
            _packetTypeMap = new Dictionary<Type, PacketType>
            {
                { typeof(WelcomePacket), PacketType.Welcome },
                { typeof(MOTDPacket), PacketType.MOTD },
                { typeof(PlayerJoinedPacket), PacketType.PlayerJoined }
            };
        }
        
        public void Send(NetPeer peer, PacketType type, object packet)
        {
            try
            {
                // 1. Serialize the packet to MessagePack
                byte[] payload = MessagePackSerializer.Serialize(packet);
                
                // 2. Create final data: [PacketType byte] + [MessagePack data]
                byte[] data = new byte[payload.Length + 1];
                data[0] = (byte)type;  // Packet type as first byte
                Buffer.BlockCopy(payload, 0, data, 1, payload.Length);
                
                Console.WriteLine($"Sending packet type: {type} (byte: {(byte)type})");
                Console.WriteLine($"Packet data length: {data.Length} bytes");
                
                // 3. Encrypt and sign the complete data
                byte[] encrypted = PacketSecurity.EncryptAndSign(data);
                
                // 4. Send to peer
                peer.Send(encrypted, DeliveryMethod.ReliableOrdered);
                
                Console.WriteLine($"Sent {type} packet to peer {peer.Id}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending packet {type} to {peer.Id}: {ex.Message}");
            }
        }
        
        public void Send<T>(NetPeer peer, T packet) where T : notnull
        {
            if (_packetTypeMap.TryGetValue(typeof(T), out var packetType))
            {
                Send(peer, packetType, packet);
            }
            else
            {
                Console.WriteLine($"No packet type mapping for {typeof(T).Name}");
            }
        }
        
        public void Broadcast(PacketType type, object packet, IEnumerable<PlayerSession> sessions)
        {
            try
            {
                // 1. Serialize the packet to MessagePack
                byte[] payload = MessagePackSerializer.Serialize(packet);
                
                // 2. Create final data: [PacketType byte] + [MessagePack data]
                byte[] data = new byte[payload.Length + 1];
                data[0] = (byte)type;  // Packet type as first byte
                Buffer.BlockCopy(payload, 0, data, 1, payload.Length);
                
                // 3. Encrypt and sign the complete data
                byte[] encrypted = PacketSecurity.EncryptAndSign(data);
                
                Console.WriteLine($"Broadcasting {type} packet to {sessions.Count()} players");
                
                // 4. Send to all sessions
                foreach (var session in sessions)
                {
                    try
                    {
                        session.Peer.Send(encrypted, DeliveryMethod.ReliableOrdered);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error broadcasting to player {session.PlayerId}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error preparing broadcast packet {type}: {ex.Message}");
            }
        }
        
        public void BroadcastToAll(PacketType type, object packet)
        {
            Console.WriteLine($"BroadcastToAll not implemented for {type}");
        }
    }
}