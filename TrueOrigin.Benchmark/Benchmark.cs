using System.Diagnostics;

namespace TrueOrigin.Benchmark
{
    internal class Benchmark :IDisposable
    {
        private readonly IPublisher publisherStrategy;
        private readonly IConsumer consumerStrategy;
        private readonly ManualResetEventSlim startEvent = new();
        private readonly ManualResetEventSlim consumerReadyEvent = new();
        private readonly ManualResetEventSlim publishingFinishedEvent = new();
        private readonly ManualResetEventSlim endEvent = new();
        private readonly Thread producerThread;
        private readonly Thread consumerThread;
        private readonly int number;

        public Benchmark(IPublisher publisher, IConsumer consumer, int number)
        {
            this.publisherStrategy = publisher;
            this.consumerStrategy = consumer;
            this.number = number;

            producerThread = new Thread(Produce);
            consumerThread = new Thread(Consume);
        }

        public (TimeSpan PublishTime, TimeSpan TotalTime) Run()
        {
            //Console.WriteLine("Starting consumer");
            consumerThread.Start();
            //Console.WriteLine("Starting publisher");
            producerThread.Start();

            var stopwatch = new Stopwatch();
            stopwatch.Start();
            startEvent.Set();

            //Console.WriteLine("Waiting for finished event");
            publishingFinishedEvent.Wait();
            var publishTime = stopwatch.Elapsed;

            //Console.WriteLine("Waiting for final end event");
            endEvent.Wait();

            stopwatch.Stop();
            //Console.WriteLine(stopwatch.Elapsed);

            consumerThread.Join();
            producerThread.Join();

            return (publishTime, stopwatch.Elapsed);
        }

        private async void Produce(object? obj)
        {
            int iter = 0;
            while (iter < number)
            {
                if (startEvent.IsSet && consumerReadyEvent.IsSet)
                {
                    //Console.WriteLine("Starting producing");
                    using (var cts = new CancellationTokenSource())
                    {
                        for (; iter < number; iter++)
                        {
                            await publisherStrategy.Publish(iter*99, cts.Token);
                        }
                        publishingFinishedEvent.Set();
                        //Console.WriteLine("Finished producing");
                    }
                }
            }
        }

        private async void Consume(object? obj)
        {
            using (var cts = new CancellationTokenSource())
            {
                int iter = 0;
                var data = new List<long>();
                void ConsumeCallback(long value)
                {
                    //Console.WriteLine($"Consuming {iter}. {value / 99}");
                    iter++;
                    data.Add(value);
                    //Console.WriteLine($"{iter} - {number}");
                    if (iter >= number)
                    {
                        cts.Cancel();
                        //Console.WriteLine("Cancelling consumer");
                        endEvent.Set();
                    }
                }

                //Console.WriteLine("Starting consuming");
                await consumerStrategy.Run(ConsumeCallback, consumerReadyEvent, cts.Token);
                //Console.WriteLine("Finished consuming");
            }
        }

        public void Dispose()
        {
            if (publisherStrategy is IDisposable d1 && d1 is not null)
            {
                d1.Dispose();
            }
            if (consumerStrategy is IDisposable d2 && d2 is not null)
            {
                d2.Dispose();
            }
        }
    }
}
