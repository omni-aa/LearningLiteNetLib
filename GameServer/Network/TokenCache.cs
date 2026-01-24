using System.Collections.Concurrent;

namespace GameServer.Network
{
    public class TokenCache : ITokenCache
    {
        private readonly ConcurrentDictionary<string, CacheEntry> _cache;
        private readonly Timer _cleanupTimer;
        
        public TokenCache()
        {
            _cache = new ConcurrentDictionary<string, CacheEntry>();
            _cleanupTimer = new Timer(CleanupExpiredEntries, null, 
                TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
        }
        
        public bool TryGet(string token, out int userId)
        {
            if (_cache.TryGetValue(token, out var entry) && 
                entry.Expiry > DateTime.UtcNow)
            {
                userId = entry.UserId;
                return true;
            }
            
            userId = 0;
            return false;
        }
        
        public void Set(string token, int userId, int ttlSeconds = 300)
        {
            var expiry = DateTime.UtcNow.AddSeconds(ttlSeconds);
            var entry = new CacheEntry(userId, expiry);
            _cache[token] = entry;
        }
        
        public void Remove(string token)
        {
            _cache.TryRemove(token, out _);
        }
        
        public void Clear()
        {
            _cache.Clear();
        }
        
        private void CleanupExpiredEntries(object? state)
        {
            var now = DateTime.UtcNow;
            var expiredTokens = _cache
                .Where(kvp => kvp.Value.Expiry <= now)
                .Select(kvp => kvp.Key)
                .ToList();
            
            foreach (var token in expiredTokens)
            {
                _cache.TryRemove(token, out _);
            }
            
            if (expiredTokens.Count > 0)
            {
                Console.WriteLine($"Cleaned up {expiredTokens.Count} expired tokens");
            }
        }
        
        private record CacheEntry(int UserId, DateTime Expiry);
        
        public void Dispose()
        {
            _cleanupTimer?.Dispose();
        }
    }
}