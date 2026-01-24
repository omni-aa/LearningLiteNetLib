using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GameLauncher
{
    class Program
    {
        private const string AUTH_SERVER_URL = "http://127.0.0.1:8080";
        private const string SERVER_LIST_URL = "http://127.0.0.1:8081/servers";
        private const string UNITY_CLIENT_EXE = @"E:\Unity Projects\LiteNetLibLearningUnityClient\bin\build3\LiteNetLibLearning.exe";

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Game Launcher ===");
            Console.WriteLine("1) Login");
            Console.WriteLine("2) Register");
            Console.Write("Select option: ");
            string option = Console.ReadLine() ?? "1";

            Console.Write("Username: ");
            string username = Console.ReadLine()!;
            Console.Write("Password: ");
            string password = Console.ReadLine()!;

            string token = string.Empty;

            if (option == "2")
            {
                bool registered = await Register(username, password);
                if (!registered)
                {
                    Console.WriteLine("Registration failed. Exiting...");
                    return;
                }
                Console.WriteLine("Registration successful! You can now log in.");
            }

            token = await Login(username, password);
            if (string.IsNullOrEmpty(token))
            {
                Console.WriteLine("Login failed. Exiting...");
                return;
            }

            Console.WriteLine($"\nLogin successful! Token: {token}");

            var servers = await FetchServerList(token);
            if (servers.Length == 0)
            {
                Console.WriteLine("No servers available. Exiting...");
                return;
            }

            Console.WriteLine("\nAvailable servers:");
            foreach (var s in servers)
                Console.WriteLine($"{s.Id}: {s.Name} ({s.IP}:{s.Port})");

            Console.Write("\nSelect server ID to connect: ");
            if (!int.TryParse(Console.ReadLine(), out int selectedId))
            {
                Console.WriteLine("Invalid selection. Exiting...");
                return;
            }

            var selected = Array.Find(servers, s => s.Id == selectedId);
            if (selected == null)
            {
                Console.WriteLine("Server not found. Exiting...");
                return;
            }

            Console.WriteLine($"\nConnecting to {selected.Name} at {selected.IP}:{selected.Port}...");

            // Launch Unity client with token/IP/port
            string unityArgs = $"--ip={selected.IP} --port={selected.Port} --token=\"{token}\"";

            var startInfo = new ProcessStartInfo
            {
                FileName = UNITY_CLIENT_EXE,
                Arguments = unityArgs,
                UseShellExecute = false,
                CreateNoWindow = false,
                WindowStyle = ProcessWindowStyle.Normal
            };

            try
            {
                Process.Start(startInfo);
                Console.WriteLine("Unity client launched successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to launch Unity client: {ex.Message}");
            }

            Console.WriteLine("Press Enter to exit launcher...");
            Console.ReadLine();
        }

        // ==========================
        // REGISTER
        // ==========================
        private static async Task<bool> Register(string username, string password)
        {
            using var client = new HttpClient();
            var data = new { Username = username, Password = password };
            var content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync($"{AUTH_SERVER_URL}/register", content);
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[Launcher] Registration failed: {response.StatusCode}");
                    var respText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"[Launcher] Response: {respText}");
                    return false;
                }

                var respJson = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[Launcher] {respJson}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Launcher] Registration exception: {ex.Message}");
                return false;
            }
        }

        // ==========================
        // LOGIN
        // ==========================
        private static async Task<string> Login(string username, string password)
        {
            using var client = new HttpClient();
            var data = new { Username = username, Password = password };
            var content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync($"{AUTH_SERVER_URL}/login", content);
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[Launcher] Login failed: {response.StatusCode}");
                    var respText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"[Launcher] Response: {respText}");
                    return string.Empty;
                }

                var respJson = await response.Content.ReadAsStringAsync();
                var loginResp = JsonSerializer.Deserialize<LoginResponse>(respJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return loginResp?.Token ?? string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Launcher] Login exception: {ex.Message}");
                return string.Empty;
            }
        }

        // ==========================
        // FETCH SERVER LIST
        // ==========================
        private static async Task<GameServerInfo[]> FetchServerList(string token)
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("X-Token", token);

            try
            {
                var response = await client.GetAsync(SERVER_LIST_URL);
                if (!response.IsSuccessStatusCode) return Array.Empty<GameServerInfo>();

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<GameServerInfo[]>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? Array.Empty<GameServerInfo>();
            }
            catch
            {
                return Array.Empty<GameServerInfo>();
            }
        }

        // ==========================
        // MODELS
        // ==========================
        private record LoginResponse { public string Token { get; init; } = ""; }
        private record GameServerInfo { public int Id { get; init; } public string Name { get; init; } = ""; public string IP { get; init; } = ""; public int Port { get; init; } }
        private record AuthRequest(string Username, string Password);
    }
}
