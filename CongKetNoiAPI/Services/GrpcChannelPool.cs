using System.Collections.Concurrent;
using CineGo.Grpc.DatVe;
using CineGo.Grpc.Gateway;
using Grpc.Net.Client;

namespace CongKetNoiAPI.Services
{
    public interface IGrpcChannelPool
    {
        CineGoServiceNode.CineGoServiceNodeClient GetClient(string grpcUrl);
        DatVeGrpc.DatVeGrpcClient GetDatVeClient(string grpcUrl);
    }

    /// <summary>
    /// Quản lý Pool kênh kết nối HTTP/2 gRPC bền vững (Multiplexed Channels)
    /// từ Cổng kết nối CongKetNoiAPI tới toàn bộ 06 dịch vụ C#, Python và Node.js.
    /// </summary>
    public sealed class GrpcChannelPool : IGrpcChannelPool, IDisposable
    {
        private readonly ConcurrentDictionary<string, GrpcChannel> _channels = new(StringComparer.OrdinalIgnoreCase);

        private GrpcChannel GetOrCreateChannel(string grpcUrl)
        {
            return _channels.GetOrAdd(grpcUrl, url =>
            {
                var handler = new SocketsHttpHandler
                {
                    EnableMultipleHttp2Connections = true,
                    PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan,
                    KeepAlivePingDelay = TimeSpan.FromSeconds(30),
                    KeepAlivePingTimeout = TimeSpan.FromSeconds(15)
                };
                return GrpcChannel.ForAddress(url, new GrpcChannelOptions
                {
                    HttpHandler = handler,
                    MaxReceiveMessageSize = 16 * 1024 * 1024,
                    MaxSendMessageSize = 16 * 1024 * 1024
                });
            });
        }

        public CineGoServiceNode.CineGoServiceNodeClient GetClient(string grpcUrl)
        {
            return new CineGoServiceNode.CineGoServiceNodeClient(GetOrCreateChannel(grpcUrl));
        }

        public DatVeGrpc.DatVeGrpcClient GetDatVeClient(string grpcUrl)
        {
            return new DatVeGrpc.DatVeGrpcClient(GetOrCreateChannel(grpcUrl));
        }

        public void Dispose()
        {
            foreach (var ch in _channels.Values)
            {
                ch.Dispose();
            }
            _channels.Clear();
        }
    }
}
