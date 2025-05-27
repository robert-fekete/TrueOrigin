using System.Linq;

namespace TrueOrigin.IntegrationTests.Helpers
{
    public class AssertUtils
    {
        public static void AreEqual<T>(ReadOnlySpan<T> span1, ReadOnlySpan<T> span2)
        {
            if (!span1.SequenceEqual(span2))
            {
                Assert.Fail($"Spans not equal. span1: [{string.Join(',', span1.ToArray())}], span2: [{string.Join(",", span2.ToArray())}]");
            }
        }

        public static void ThrowsException<T>(Action action, Action<T> matcher)
        {
            try
            {
                action();
            }
            catch (Exception ex) when (ex is T tex)
            {
                matcher(tex);
                return;
            }
            catch (Exception ex)
            {
                Assert.Fail($"Expected {typeof(T)} to be thrown, but {ex.GetType().Name} was thrown");
                return;
            }
            Assert.Fail($"Expected {typeof(T)} to be thrown, but there was no exception");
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
                return;
            }
            catch (Exception ex)
            {
                Assert.Fail($"Expected {typeof(T)} to be thrown, but {ex.GetType().Name} was thrown");
                return;
            }
            Assert.Fail($"Expected {typeof(T)} to be thrown, but there was no exception");
        }
    }
}
