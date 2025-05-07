namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileSynchronizationContext : IDisposable
    {
        private readonly AutoResetEvent writerFreeEvent = new(true);

        private int users = 0;
        private volatile bool isDisposed = false;

        public void ClaimWriter()
        {
            Interlocked.Increment(ref users);
            writerFreeEvent.WaitOne();
        }

        public void ClaimReader()
        {
            Interlocked.Increment(ref users);
        }

        public void ReleaseReader()
        {
            Interlocked.Decrement(ref users);
        }

        public void ReleaseWriter()
        {
            Interlocked.Decrement(ref users);
            writerFreeEvent.Set();
        }

        internal bool IsInUse()
        {
            return Volatile.Read(ref users) > 0;
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            writerFreeEvent?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
