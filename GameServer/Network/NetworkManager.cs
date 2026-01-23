using System;
using System.Threading;
using LiteNetLib;
using ServerLibrary;
using Shared;

public class NetworkManager
{
    private readonly EventBasedNetListener listener;
    private readonly NetManager server;
    private readonly PacketManager packetManager;
    private readonly PlayerManager players;

    public NetworkManager(PlayerManager players)
    {
        this.players = players;

        listener = new EventBasedNetListener();
        server = new NetManager(listener);
        packetManager = new PacketManager();

        RegisterHandlers();

        listener.ConnectionRequestEvent += req => req.AcceptIfKey("MMO_KEY");
        listener.NetworkReceiveEvent += OnReceive;
        listener.PeerDisconnectedEvent += OnDisconnect;
    }

    public void Start(int port)
    {
        server.Start(port);
        new Thread(() =>
        {
            while (true)
            {
                server.PollEvents();
                Thread.Sleep(10);
            }
        }).Start();
    }

    private void RegisterHandlers()
    {
        new AuthHandler(packetManager, players);
        new WorldHandler(packetManager, players);
    }

    private void OnReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod method)
    {
        byte[] receivedData = reader.GetRemainingBytes();
        reader.Recycle();

        if (receivedData.Length < 32)
        {
            Console.WriteLine($"Packet too short from peer {peer.Id}");
            peer.Disconnect();
            return;
        }

        byte[] hmac = new byte[32];
        byte[] encrypted = new byte[receivedData.Length - 32];
        Array.Copy(receivedData, 0, hmac, 0, 32);
        Array.Copy(receivedData, 32, encrypted, 0, encrypted.Length);

        if (!PacketSecurity.Verify(encrypted, hmac))
        {
            Console.WriteLine($"HMAC verification failed from peer {peer.Id}");
            peer.Disconnect();
            return;
        }

        byte[] packetData = PacketSecurity.Decrypt(encrypted);
        PacketType type = (PacketType)packetData[0];
        byte[] payload = new byte[packetData.Length - 1];
        Array.Copy(packetData, 1, payload, 0, payload.Length);

        packetManager.Handle(peer, type, payload);
    }

    private void OnDisconnect(NetPeer peer, DisconnectInfo info)
    {
        if (players.RemoveSession(peer, out var session))
            Console.WriteLine($"Player {session.PlayerId} disconnected");
    }

    public PacketSender GetSender() => new PacketSender();
}
