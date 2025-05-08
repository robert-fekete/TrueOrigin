namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileSynchronizationContext : IDisposable
    {
        private readonly AutoResetEvent writerFreeEvent = new(true);

        private int users = 0;
        private volatile bool isDisposed = false;
        private Func<bool> disposeCallback;

        public SegmentFileSynchronizationContext(Func<bool> disposeCallback)
        {
            this.disposeCallback = disposeCallback;
        }

        public void ClaimWriter()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            Interlocked.Increment(ref users);
            writerFreeEvent.WaitOne();
        }

        public void ClaimReader()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            Interlocked.Increment(ref users);
        }

        public void ReleaseReader(bool disposeSegmentFile)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            Interlocked.Decrement(ref users);
            if (disposeSegmentFile)
            {
                DisposeSegmentFileIfNotUsed();
            }
        }

        public void ReleaseWriter()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            Interlocked.Decrement(ref users);
            writerFreeEvent.Set();
            DisposeSegmentFileIfNotUsed();
        }

        private void DisposeSegmentFileIfNotUsed()
        {
            if (!IsInUse())
            {
                disposeCallback();
            }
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
