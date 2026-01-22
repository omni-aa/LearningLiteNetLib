using System;
using System.Collections.Generic;
using LiteNetLib;
using MessagePack;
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

    public static byte[] Serialize<T>(PacketType type, T packet)
    {
        byte[] data = MessagePackSerializer.Serialize(packet);
        byte[] buffer = new byte[data.Length + 1];
        buffer[0] = (byte)type;
        Array.Copy(data, 0, buffer, 1, data.Length);
        return buffer;
    }
}