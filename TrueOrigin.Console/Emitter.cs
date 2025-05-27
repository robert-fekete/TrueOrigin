using TrueOrigin.Client;

namespace TrueOrigin.Console
{
    internal class Emitter
    {
        private readonly IMetricsClient client;
        private readonly string name;
        private readonly ManualResetEventSlim stopEvent = new();
        private readonly Thread worker;

        public Emitter(IMetricsClient client, string name)
        {
            this.client = client;
            this.name = name;
            worker = new Thread(Emit);
        }

        public void Start()
        {
            worker.Start();
        }

        private void Emit(object? obj)
        {
            int emitBeforeSleep = 100;
            //int emitBeforeSleep = 1000;
            while (!stopEvent.IsSet)
            {
                for (int i = 0; i < emitBeforeSleep; i++)
                {
                    client.Emit(DateTime.UtcNow.Minute, "TestNS", "Random metrics", ("thread", name));
                }
                Thread.Sleep(100);
            }
        }

        public void Stop()
        {
            stopEvent.Set();
            worker.Join();
        }
    }
}
