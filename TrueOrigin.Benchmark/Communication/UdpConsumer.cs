using System.Net;
using System.Net.Sockets;

namespace TrueOrigin.Benchmark.Communication
{
    internal class UdpConsumer : IConsumer
    {
        private readonly int port;

        public UdpConsumer(int port)
        {
            this.port = port;
        }

        public async Task Run(Action<long> callback, ManualResetEventSlim consumerReadyEvent, CancellationToken token)
        {
            var task = Loop(callback, token);
            //Console.Out.WriteLine($"Setting ready flag");
            consumerReadyEvent.Set();
            await task;
        }

        private async Task Loop(Action<long> callback, CancellationToken token)
        {
            using (var client = new UdpClient(new IPEndPoint(IPAddress.Any, port)))
            {
                while (!token.IsCancellationRequested)
                {
                    //Console.Out.WriteLine($"Server listening...");
                    var received = await client.ReceiveAsync(token);
                    var data = BitConverter.ToInt64(received.Buffer);
                    callback(data);
                }
            }
        }
    }
}
