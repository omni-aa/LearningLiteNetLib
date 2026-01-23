using LiteNetLib;
using Shared;
using System;
using ServerLibrary;

public class PacketSender
{
    public void Send(NetPeer peer, PacketType type, object packet)
    {
        byte[] data = PacketManager.Serialize(type, packet);
        byte[] encrypted = PacketSecurity.Encrypt(data);
        byte[] hmac = PacketSecurity.HMAC(encrypted);

        byte[] finalData = new byte[hmac.Length + encrypted.Length];
        Buffer.BlockCopy(hmac, 0, finalData, 0, hmac.Length);
        Buffer.BlockCopy(encrypted, 0, finalData, hmac.Length, encrypted.Length);

        peer.Send(finalData, DeliveryMethod.ReliableOrdered);
    }

    public void Broadcast(PacketType type, object packet, IEnumerable<PlayerSession> sessions)
    {
        foreach (var session in sessions)
            Send(session.Peer, type, packet);
    }
    // 🔹 New method for sending AuthPacket
    public void SendAuth(NetPeer peer, string token)
    {
        Send(peer, PacketType.Auth, new AuthPacket { Token = token });
    }
}