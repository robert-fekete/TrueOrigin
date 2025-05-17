using Common.Core.Utils;
using TrueOrigin.Core.Cache.Leasing;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileCache : IDisposable
    {
        Task<Optional<ReferenceCounted<SegmentFile>.Lease>> TryGetSegmentFile(SegmentFileKey key, bool createIfDoesntExist, CancellationToken cancellationToken);
    }
}