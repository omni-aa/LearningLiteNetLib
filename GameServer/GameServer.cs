using System;
using System.Collections.Generic;
using System.Threading;
using LiteNetLib;
using MessagePack;
using Shared;

class GameServer
{
    private EventBasedNetListener listener = null!;
    private NetManager server = null!;
    private PacketManager packetManager = null!;
    private Dictionary<NetPeer, PlayerSession> _sessions = new();
    private int _nextPlayerId = 1;

    static void Main()
    {
        new GameServer().Start();
        Console.ReadLine();
    }

    private void Start()
    {
        listener = new EventBasedNetListener();
        server = new NetManager(listener);
        packetManager = new PacketManager();

        RegisterPackets();

        server.Start(9050);
        Console.WriteLine("GameServer started on port 9050");

        listener.ConnectionRequestEvent += req => req.AcceptIfKey("MMO_KEY");
        listener.NetworkReceiveEvent += OnReceive;
        listener.PeerDisconnectedEvent += OnDisconnect;

        while (true)
        {
            server.PollEvents();
            Thread.Sleep(10);
        }
    }

    private void RegisterPackets()
    {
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

        int playerId = _nextPlayerId++;
        var session = new PlayerSession(playerId, peer);
        _sessions[peer] = session;

        Console.WriteLine($"Player {playerId} authenticated");

        SendWelcome(session);
        BroadcastPlayerJoined(session);
        SendMOTD(session);
    }

    // -------------------- Secure Packet --------------------
    private void SendSecurePacket(NetPeer peer, PacketType type, object packet)
    {
        byte[] data = PacketManager.Serialize(type, packet);
        byte[] encrypted = PacketSecurity.Encrypt(data);
        byte[] hmac = PacketSecurity.HMAC(encrypted);

        byte[] finalData = new byte[hmac.Length + encrypted.Length];
        Buffer.BlockCopy(hmac, 0, finalData, 0, hmac.Length);
        Buffer.BlockCopy(encrypted, 0, finalData, hmac.Length, encrypted.Length);

        peer.Send(finalData, DeliveryMethod.ReliableOrdered);
    }

    private void SendWelcome(PlayerSession session)
    {
        var packet = new WelcomePacket
        {
            PlayerId = session.PlayerId,
            Message = "Welcome to the world"
        };
        SendSecurePacket(session.Peer, PacketType.Welcome, packet);
    }

    private void BroadcastPlayerJoined(PlayerSession newSession)
    {
        var packet = new PlayerJoinedPacket { PlayerId = newSession.PlayerId };
        foreach (var session in _sessions.Values)
        {
            if (session != newSession)
                SendSecurePacket(session.Peer, PacketType.PlayerJoined, packet);
        }
    }

    private void SendMOTD(PlayerSession session)
    {
        var packet = new MOTDPacket { Message = "Welcome! Today's tip: Always check your loot!" };
        SendSecurePacket(session.Peer, PacketType.MOTD, packet);
    }

    // -------------------- Receive --------------------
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

    // -------------------- Disconnect --------------------
    private void OnDisconnect(NetPeer peer, DisconnectInfo info)
    {
        if (_sessions.Remove(peer, out var session))
            Console.WriteLine($"Player {session.PlayerId} disconnected");
    }
}