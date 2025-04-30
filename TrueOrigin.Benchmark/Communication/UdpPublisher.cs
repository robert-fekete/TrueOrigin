using System.Net.Sockets;

namespace TrueOrigin.Benchmark.Communication
{
    internal class UdpPublisher : IPublisher, IDisposable
    {
        private readonly int port;
        private UdpClient? client;

        public UdpPublisher(int port)
        {
            this.port = port;
        }

        public void Dispose()
        {
            if (client is not null)
            {
                client.Dispose();
            }
        }

        public async Task Publish(long data, CancellationToken token)
        {
            if (client is null)
            {
                //Console.Out.WriteLine($"Connecting to server");
                client = new UdpClient("127.0.0.1", port);
            }
            //Console.Out.WriteLine($"Publishing {data}");
            var bytes = BitConverter.GetBytes(data);
            await client.SendAsync(bytes, token);
        }
    }
}
