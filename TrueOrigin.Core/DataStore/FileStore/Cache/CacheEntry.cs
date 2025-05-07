namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    internal class CacheEntry<T>
    {
        private readonly TimeSpan timeToLive;

        public CacheEntry(T item, DateTime bucketStart, TimeSpan timeToLive)
        {
            Item = item;
            BucketStart = bucketStart;
            this.timeToLive = timeToLive;
            Touch();
        }

        public DateTime LastAccessed { get; set; }

        internal T Item { get; }
        public DateTime BucketStart { get; }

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
