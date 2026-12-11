using System.Collections.Concurrent;

namespace CongKetNoiAPI.Services
{
    public record CachedIdempotentResponse(
        int StatusCode,
        string ContentType,
        string JsonBody,
        DateTimeOffset ExpiresAt);

    /// <summary>
    /// Lưu trữ phản hồi lũy đẳng theo khóa X-Idempotency-Key (TTL 15 phút) nhằm tránh tạo trùng đơn/giao dịch khi retry.
    /// </summary>
    public class IdempotencyStore
    {
        private readonly ConcurrentDictionary<string, CachedIdempotentResponse> _cache = new(StringComparer.Ordinal);

        public bool TryGet(string compositeKey, out CachedIdempotentResponse? response)
        {
            if (_cache.TryGetValue(compositeKey, out var cached))
            {
                if (cached.ExpiresAt > DateTimeOffset.UtcNow)
                {
                    response = cached;
                    return true;
                }
                _cache.TryRemove(compositeKey, out _);
            }

            response = null;
            return false;
        }

        public void Set(string compositeKey, int statusCode, string contentType, string jsonBody, int ttlMinutes = 15)
        {
            _cache[compositeKey] = new CachedIdempotentResponse(
                statusCode,
                contentType,
                jsonBody,
                DateTimeOffset.UtcNow.AddMinutes(ttlMinutes));
        }
    }
}
