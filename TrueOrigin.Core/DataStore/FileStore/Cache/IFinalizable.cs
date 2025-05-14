namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    internal interface IFinalizable : IDisposable
    {
        void CleanUp();
    }
}
