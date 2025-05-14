namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    class ReferenceCounted<T> where T : IFinalizable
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
                lease = null!;
                return false;
            }

            lease = new Lease(this);
            return true;
        }

        private void Release()
        {
            if (Interlocked.Decrement(ref referenceCount) == 0 && isDisposed)
            {
                CleanUpValue();
            }
        }

        public void MarkForDisposal()
        {
            isDisposed = true;
            if (referenceCount == 0)
            {
                CleanUpValue();
            }
        }

        private void CleanUpValue()
        {
            value.CleanUp();
            value.Dispose();
        }

        public class Lease : IDisposable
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
