namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    class ReferenceCounted<T> where T : IDisposable
    {
        private readonly T value;

        private volatile int referenceCount = 0;
        private volatile bool isDisposed = false;

        public ReferenceCounted(T value)
        {
            this.value = value;
        }

        public T Value => value;
        public bool IsDisposed => isDisposed;

        public bool TryClaim(out Lease lease)
        {
            Interlocked.Increment(ref referenceCount);
            if (isDisposed)
            {
                Interlocked.Decrement(ref referenceCount);
                lease = default;
                return false;
            }

            lease = new Lease(this);
            return true;
        }

        private void Release()
        {
            if (isDisposed && Interlocked.Decrement(ref referenceCount) == 0)
            {
                value.Dispose();
            }
        }

        public void MarkForDisposal()
        {
            isDisposed = true;
            if (referenceCount == 0)
            {
                value.Dispose();
            }
        }

        public struct Lease : IDisposable
        {
            private ReferenceCounted<T>? owner;
            public Lease(ReferenceCounted<T> owner)
            {
                this.owner = owner;
            }

            public T Value
            {
                get
                {
                    if (owner?.IsDisposed ?? true)
                    {
                        throw new ObjectDisposedException(nameof(Lease));
                    }

                    return owner.Value;
                }
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref owner, null)?.Release();
            }
        }
    }
}
