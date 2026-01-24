using System.Net.Http;
using System.Text.Json;
using GameServer.Models;

namespace GameServer.Network
{
    public class AuthClient : IAuthClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _authServerUrl;
        
        public AuthClient(string authServerUrl = "http://127.0.0.1:8080")
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(5)
            };
            _authServerUrl = authServerUrl;
        }
        
        public async Task<TokenValidationResult> ValidateTokenAsync(string token, CancellationToken ct = default)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Get, $"{_authServerUrl}/validate");
                request.Headers.Add("X-Token", token);
                
                var response = await _httpClient.SendAsync(request, ct);
                
                if (!response.IsSuccessStatusCode)
                    return new TokenValidationResult(false);
                
                var json = await response.Content.ReadAsStringAsync(ct);
                var result = JsonSerializer.Deserialize<TokenValidationResponse>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                if (result == null || !result.Valid || !result.UserId.HasValue)
                    return new TokenValidationResult(false);
                
                return new TokenValidationResult(true, result.UserId.Value);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Token validation cancelled");
                return new TokenValidationResult(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Token validation error: {ex.Message}");
                return new TokenValidationResult(false);
            }
        }
        
        public void Dispose()
        {
            _httpClient.Dispose();
            GC.SuppressFinalize(this);
        }
        
        private record TokenValidationResponse(bool Valid, int? UserId = null);
    }
}