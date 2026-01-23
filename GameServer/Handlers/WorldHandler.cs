using LiteNetLib;
using MessagePack;
using ServerLibrary;
using Shared;

public class WorldHandler
{
    private PacketManager packets;
    private PlayerManager players;

    public WorldHandler(PacketManager pm, PlayerManager playerManager)
    {
        packets = pm;
        players = playerManager;

        packets.Register(PacketType.PlayerJoined, HandlePlayerJoined);
    }

    private void HandlePlayerJoined(NetPeer peer, byte[] payload)
    {
        var packet = MessagePackSerializer.Deserialize<PlayerJoinedPacket>(payload);
        Console.WriteLine($"PLAYER JOINED | ID={packet.PlayerId}");
    }

    
}