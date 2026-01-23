using System;
using System.Collections.Generic;
using LiteNetLib;
using MessagePack;
using ServerLibrary;
using Shared;

public class PacketManager
{
    public delegate void Handler(NetPeer peer, byte[] payload);
    private readonly Dictionary<PacketType, Handler> handlers = new();

    public void Register(PacketType type, Handler handler)
    {
        handlers[type] = handler;
    }

    public void Handle(NetPeer peer, PacketType type, byte[] payload)
    {
        if (!handlers.TryGetValue(type, out var handler))
        {
            Console.WriteLine($"Unhandled packet {type}");
            return;
        }

        handler(peer, payload);
    }

    public void HandleIncoming(NetPeer peer, byte[] receivedData)
    {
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

        Handle(peer, type, payload);
    }

    public static byte[] Serialize<T>(PacketType type, T packet)
    {
        byte[] data = MessagePackSerializer.Serialize(packet);
        byte[] buffer = new byte[data.Length + 1];
        buffer[0] = (byte)type;
        Array.Copy(data, 0, buffer, 1, data.Length);
        return buffer;
    }
}