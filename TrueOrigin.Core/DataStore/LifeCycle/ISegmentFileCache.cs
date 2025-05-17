using Common.Core.Utils;
using TrueOrigin.Core.Cache.Leasing;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal interface ISegmentFileCache : IDisposable
    {
        Task<Optional<ReferenceCounted<SegmentFile>.Lease>> TryGetSegmentFile(SegmentFileKey key, bool createIfDoesntExist, CancellationToken cancellationToken);
    }
}