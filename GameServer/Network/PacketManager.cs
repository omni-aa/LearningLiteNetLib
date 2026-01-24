using LiteNetLib;
using SharedLibrary;

namespace GameServer.Network
{
    public class PacketManager : IPacketManager
    {
        private readonly Dictionary<PacketType, Action<NetPeer, byte[]>> _handlers;
        
        public PacketManager()
        {
            _handlers = new Dictionary<PacketType, Action<NetPeer, byte[]>>();
            Console.WriteLine($"=== PacketManager Created ===");
            Console.WriteLine($"Instance HashCode: {this.GetHashCode()}");
        }
        
        public void Register(PacketType type, Action<NetPeer, byte[]> handler)
        {
            _handlers[type] = handler;
            Console.WriteLine($"✓ Registered handler for: {type}");
        }
        
        public void Unregister(PacketType type)
        {
            _handlers.Remove(type);
        }
        
        public bool HasHandler(PacketType type) 
        {
            return _handlers.ContainsKey(type);
        }
        
        public void HandlePacket(PacketType type, NetPeer peer, byte[] payload)
        {
            if (_handlers.TryGetValue(type, out var handler))
            {
                Console.WriteLine($"Handling {type} packet from peer {peer.Id}");
                try
                {
                    handler(peer, payload);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling packet {type}: {ex.Message}\n{ex.StackTrace}");
                }
            }
            else
            {
                Console.WriteLine($"✗ No handler registered for packet type: {type}");
            }
        }
    }
}