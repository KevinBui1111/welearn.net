using System.Diagnostics;
using Xunit;

public class TaskRunVsDirectAwaitTests
{
    // Simulates a "fake async" or heavy-startup async method:
    // Does 300ms of synchronous CPU/blocking work BEFORE yielding at an await.
    private static async Task<int> HybridMethodAsync(Action<int> reportStartThreadId)
    {
        reportStartThreadId(Environment.CurrentManagedThreadId);

        // Synchronous CPU-bound / blocking work before the first true await
        Thread.Sleep(300);

        // Truly asynchronous I/O part
        await Task.Delay(50);
        return 42;
    }

    [Fact]
    public async Task DirectAwait_RunsPreAwaitWorkOnCallerThread_AndBlocksCaller()
    {
        int callerThreadId = Environment.CurrentManagedThreadId;
        int methodStartThreadId = -1;

        var sw = Stopwatch.StartNew();

        // Calling MethodAsync() runs its synchronous preamble inline on the caller thread
        Task<int> pendingTask = HybridMethodAsync(id => methodStartThreadId = id);

        sw.Stop();

        // Proof 1: The synchronous part ran on the exact same thread as the caller
        Assert.Equal(callerThreadId, methodStartThreadId);

        // Proof 2: The caller was blocked for ~300ms BEFORE even reaching 'await'
        Assert.True(sw.ElapsedMilliseconds >= 300, $"Expected >=250ms block, got {sw.ElapsedMilliseconds}ms");

        int result = await pendingTask;
        Assert.Equal(42, result);
    }

    [Fact]
    public async Task TaskRunAwait_OffloadsPreAwaitWorkToThreadPool_CallerReturnsImmediately()
    {
        int callerThreadId = Environment.CurrentManagedThreadId;
        int methodStartThreadId = -1;

        var sw = Stopwatch.StartNew();

        // Wrapping in Task.Run pushes the synchronous preamble onto a ThreadPool thread
        Task<int> pendingTask = Task.Run(() => HybridMethodAsync(id => methodStartThreadId = id));

        sw.Stop();

        // Proof 1: Caller was NOT blocked by the 300ms synchronous work
        Assert.True(sw.ElapsedMilliseconds < 100, $"Expected immediate return, took {sw.ElapsedMilliseconds}ms");

        int result = await pendingTask;

        // Proof 2: The synchronous part executed on a different (ThreadPool) thread
        Assert.NotEqual(callerThreadId, methodStartThreadId);
        Assert.Equal(42, result);
    }
}
