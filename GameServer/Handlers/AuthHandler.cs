using LiteNetLib;
using MessagePack;
using ServerLibrary;
using Shared;

public class AuthHandler
{
    private readonly PacketManager packetManager;
    private readonly PlayerManager players;
    private readonly PacketSender sender;

    public AuthHandler(PacketManager pm, PlayerManager players)
    {
        packetManager = pm;
        this.players = players;
        sender = new PacketSender();

        packetManager.Register(PacketType.Auth, HandleAuth);
    }

    private void HandleAuth(NetPeer peer, byte[] payload)
    {
        var auth = MessagePackSerializer.Deserialize<AuthPacket>(payload);

        if (string.IsNullOrEmpty(auth.Token))
        {
            peer.Disconnect();
            return;
        }

        var session = players.CreateSession(peer);

        Console.WriteLine($"Player {session.PlayerId} authenticated");

        // Send packets
        sender.Send(peer, PacketType.Welcome, new WelcomePacket
        {
            PlayerId = session.PlayerId,
            Message = "Welcome to the world"
        });

        sender.Broadcast(PacketType.PlayerJoined, new PlayerJoinedPacket
        {
            PlayerId = session.PlayerId
        }, players.GetAllSessions());

        sender.Send(peer, PacketType.MOTD, new MOTDPacket
        {
            Message = "Welcome! Today's tip: Always check your loot!"
        });
    }
}