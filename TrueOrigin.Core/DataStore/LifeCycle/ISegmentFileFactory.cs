using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal interface ISegmentFileFactory
    {
        Task<SegmentFile> Create(SegmentFileKey key, CancellationToken cancellationToken);
        Task<bool> Exists(SegmentFileKey key, CancellationToken cancellation);
    }
}