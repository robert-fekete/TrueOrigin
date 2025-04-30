using System.Net.Sockets;
using System.Net;

namespace TrueOrigin.Benchmark.Communication
{
    internal class TcpConsumer : IConsumer
    {
        private readonly int port;

        public TcpConsumer(int port)
        {
            this.port = port;
        }

        public async Task Run(Action<long> callback, ManualResetEventSlim consumerReadyEvent, CancellationToken token)
        {
            var task = Loop(callback, token);
            consumerReadyEvent.Set();
            await task;
        }

        private async Task Loop(Action<long> callback, CancellationToken token)
        {
            var buffer = new byte[8];
            var listener = new TcpListener(new IPEndPoint(IPAddress.Any, port));
            listener.Start();
            using (var handler = await listener.AcceptTcpClientAsync(token))
            using (var stream = handler.GetStream())
            {
                while (!token.IsCancellationRequested)
                {
                    var received = await stream.ReadAsync(buffer, 0, 8, token);
                    var data = BitConverter.ToInt64(buffer);
                    callback(data);
                }
            }
            listener.Stop();
        }
    }
}
