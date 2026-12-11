using System.Collections.Concurrent;
using System.Text.Json;

namespace CongKetNoiAPI.Services
{
    public class GatewayTraceEntry
    {
        public string Timestamp { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = string.Empty;
        public string? BusinessKey { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string ServiceId { get; set; } = string.Empty;
        public string GrpcTarget { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public long DurationMs { get; set; }
        public int Attempts { get; set; }
        public string ErrorType { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string? UserRole { get; set; }
    }

    /// <summary>
    /// Lưu trữ nhật ký phân tán theo Correlation ID / Business ID vào bộ nhớ đệm và tệp logs/cinego_traces.jsonl.
    /// </summary>
    public class TraceLogStore
    {
        private readonly ConcurrentQueue<GatewayTraceEntry> _recent = new();
        private readonly object _fileLock = new();
        private readonly string _logFilePath;
        private const int MaxInMemory = 500;

        public TraceLogStore(IWebHostEnvironment env)
        {
            var logDir = Path.Combine(env.ContentRootPath, "logs");
            Directory.CreateDirectory(logDir);
            _logFilePath = Path.Combine(logDir, "cinego_traces.jsonl");
        }

        public void Record(GatewayTraceEntry entry)
        {
            _recent.Enqueue(entry);
            while (_recent.Count > MaxInMemory)
            {
                _recent.TryDequeue(out _);
            }

            try
            {
                var line = JsonSerializer.Serialize(entry);
                lock (_fileLock)
                {
                    File.AppendAllText(_logFilePath, line + Environment.NewLine);
                }
            }
            catch
            {
                // Không làm gián đoạn luồng API nếu file log tạm thời bị khóa
            }
        }

        public List<GatewayTraceEntry> GetRecent(int limit = 100)
        {
            return _recent.Reverse().Take(Math.Clamp(limit, 1, 500)).ToList();
        }

        public List<GatewayTraceEntry> FindByCorrelationOrBusinessId(string key)
        {
            return _recent
                .Where(e =>
                    string.Equals(e.CorrelationId, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(e.BusinessKey, key, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
