namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    class ReferenceCounted<T> where T : IDisposable
    {
        private readonly T value;

        /// isMarkedForDisposal and isDisposed both signals a state transition <summary>
        /// 1. When both of them are false new lease can be claimed
        /// 2. Once the object is marked for disposal it won't give out any more leases,
        /// but the existing leases are still valid to be used
        /// 3. Once all leases are released the object can be disposed and it will set 
        /// isDisposed to true. At this point the leases will throw an exception if 
        /// someone tries to access the Value. Fortunately, there shouldn't be any active
        /// lease out at this point as we don't hand out leases after it is marked for disposal
        /// </summary>
        private volatile bool isMarkedForDisposal = false;
        private volatile bool isDisposed = false;
        private volatile int referenceCount = 0;

        public ReferenceCounted(T value)
        {
            this.value = value;
        }

        public T Value => value;
        public bool IsDisposed => isDisposed;

        public bool TryClaim(out Lease lease)
        {
            Interlocked.Increment(ref referenceCount);
            if (isMarkedForDisposal)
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
            if (Interlocked.Decrement(ref referenceCount) == 0 && isMarkedForDisposal)
            {
                DisposeValue();
            }
        }

        public void MarkForDisposal()
        {
            isMarkedForDisposal = true;
            if (referenceCount == 0)
            {
                DisposeValue();
            }
        }

        private void DisposeValue()
        {
            isDisposed = true;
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
