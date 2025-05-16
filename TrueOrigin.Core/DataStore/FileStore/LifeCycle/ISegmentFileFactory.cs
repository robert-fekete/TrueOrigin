using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileFactory
    {
        Task<SegmentFile> Create(SegmentFileKey key, CancellationToken cancellationToken);
        bool Exists(SegmentFileKey key);
    }
}