namespace TrueOrigin.Core.DataStore.FileStore
{
    public interface ISegmentFileDebugViewFactory
    {
        ISegmentFileDebugView GetSegmentFile(string filePath);
    }
}
