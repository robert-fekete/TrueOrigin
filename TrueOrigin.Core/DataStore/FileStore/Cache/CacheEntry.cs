namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    internal class CacheEntry<T>
    {
        private readonly T item;
        private readonly TimeSpan timeToLive;

        public CacheEntry(T item, DateTime bucketStart, TimeSpan timeToLive)
        {
            this.item = item;
            BucketStart = bucketStart;
            this.timeToLive = timeToLive;
            Touch();
        }

        public DateTime LastAccessed { get; set; }

        public DateTime BucketStart { get; }
        internal T Item
        {
            get
            {
                Touch();
                return item;
            }
        }

        public void Touch()
        {
            LastAccessed = DateTime.UtcNow;
        }

        public bool IsExpired()
        {
            return LastAccessed.Add(timeToLive) < DateTime.UtcNow;
        }
    }
}
