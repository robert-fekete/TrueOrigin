using System.Net;
using System.Net.Sockets;

namespace TrueOrigin.Benchmark.Communication
{
    internal class TcpPublisher : IPublisher, IDisposable
    {
        private readonly int port;
        private TcpClient? client;
        private NetworkStream? stream;

        public TcpPublisher(int port)
        {
            this.port = port;
        }

        public async Task Publish(long data, CancellationToken token)
        {
            if (client is null)
            {
                client = new TcpClient();
                await client.ConnectAsync(new IPEndPoint(IPAddress.Loopback, port), token);
                stream = client.GetStream();
            }

            var bytes = BitConverter.GetBytes(data);
            await stream!.WriteAsync(bytes, token);
        }

        public void Dispose()
        {
            if (stream is not null)
            {
                stream.Dispose();
            }
            if (client is not null)
            {
                client.Dispose();
            }
        }
    }
}
