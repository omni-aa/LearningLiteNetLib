using LiteNetLib;
using MessagePack;
using Shared;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ServerLibrary;

public class AuthHandler
{
    private readonly PacketManager packetManager;
    private readonly PlayerManager players;
    private readonly PacketSender sender;

    private const string AUTH_SERVER_VALIDATE_URL = "http://127.0.0.1:8080/validate";

    public AuthHandler(PacketManager pm, PlayerManager players)
    {
        packetManager = pm;
        this.players = players;
        sender = new PacketSender();

        packetManager.Register(PacketType.Auth, HandleAuth);
    }

    private async void HandleAuth(NetPeer peer, byte[] payload)
    {
        var auth = MessagePackSerializer.Deserialize<AuthPacket>(payload);

        if (string.IsNullOrEmpty(auth.Token))
        {
            peer.Disconnect();
            return;
        }

        bool valid = await ValidateToken(auth.Token);
        if (!valid)
        {
            Console.WriteLine($"Player attempted login with invalid token: {auth.Token}");
            peer.Disconnect();
            return;
        }

        var session = players.CreateSession(peer);
        Console.WriteLine($"Player {session.PlayerId} authenticated");

        // Send welcome packets
        sender.Send(peer, PacketType.Welcome, new WelcomePacket
        {
            PlayerId = session.PlayerId,
            Message = "Welcome to the world!"
        });
        sender.Send(peer,PacketType.MOTD ,new MOTDPacket
        {
            Message = "Iris Xinmei Mckenney Adorablee !!! "
        });

        sender.Broadcast(PacketType.PlayerJoined, new PlayerJoinedPacket
        {
            PlayerId = session.PlayerId
        }, players.GetAllSessions());
    }

    private async Task<bool> ValidateToken(string token)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("X-Token", token);

        try
        {
            var response = await client.GetAsync(AUTH_SERVER_VALIDATE_URL);
            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<ValidateResponse>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return result?.Valid ?? false;
        }
        catch
        {
            return false;
        }
    }

    private record ValidateResponse { public bool Valid { get; init; } }
}
