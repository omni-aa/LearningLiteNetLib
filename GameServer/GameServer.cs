using System;

class GameServer
{
    private NetworkManager network;
    private PlayerManager players;

    static void Main()
    {
        var server = new GameServer();
        server.Start();
        Console.ReadLine();
    }

    public void Start()
    {
        players = new PlayerManager();
        network = new NetworkManager(players);

        network.Start(9050);

        Console.WriteLine("GameServer started on port 9050");
    }
}