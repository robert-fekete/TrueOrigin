using Common.Database;

namespace TrueOrigin.Core.DataStore.PathResolution
{
    internal record PathSegmentEntry(long ID, string Namespace, string Topic, string Segment) : IDatabaseModel
    { }
}
