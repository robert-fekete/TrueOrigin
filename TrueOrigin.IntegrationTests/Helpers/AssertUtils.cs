namespace TrueOrigin.IntegrationTests.Helpers
{
    internal class AssertUtils
    {
        public static void ThrowsException<T>(Action action, Action<T> matcher)
        {
            try
            {
                action();
            }
            catch (Exception ex) when (ex is T tex)
            {
                matcher(tex);
            }
        }
        public static async Task ThrowsException<T>(Func<Task> action, Action<T> matcher)
        {
            try
            {
                await action();
            }
            catch (Exception ex) when (ex is T tex)
            {
                matcher(tex);
            }
        }
    }
}
