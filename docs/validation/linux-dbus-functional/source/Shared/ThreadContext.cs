using System.Collections.Concurrent;
using System.Diagnostics;

internal sealed class ThreadContext : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> queue = [];
    private readonly object gate = new();
    private bool disposed;
    public int Posts { get; private set; }
    public int LatePosts { get; private set; }
    public override void Post(SendOrPostCallback callback, object? state)
    {
        lock (gate)
        {
            if (disposed) { LatePosts++; return; }
            Posts++;
            queue.Add((callback, state));
        }
    }
    public override void Send(SendOrPostCallback callback, object? state) => throw new InvalidOperationException("A transport must not synchronously Send into this UI-style context.");
    public void Dispose() { lock (gate) { disposed = true; queue.Dispose(); } }

    public static async Task<(int ThreadId, int Posts)> RunAsync(Func<Task> action)
    {
        var completion = new TaskCompletionSource<(int ThreadId, int Posts)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            using var context = new ThreadContext();
            var previous = Current;
            SetSynchronizationContext(context);
            try
            {
                var work = action();
                var timer = Stopwatch.StartNew();
                while (!work.IsCompleted)
                {
                    if (timer.Elapsed > TimeSpan.FromSeconds(8)) throw new TimeoutException("UI-style asynchronous context pump did not complete in eight seconds.");
                    if (context.queue.TryTake(out var item, 20)) item.Callback(item.State);
                }
                work.GetAwaiter().GetResult();
                completion.SetResult((Environment.CurrentManagedThreadId, context.Posts));
            }
            catch (Exception error) { completion.SetException(error); }
            finally { SetSynchronizationContext(previous); }
        }) { IsBackground = true, Name = "owned-dbus-functional-ui-context" };
        thread.Start();
        try { return await completion.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false); }
        finally { if (!thread.Join(TimeSpan.FromSeconds(1))) throw new TimeoutException("Owned UI-style worker did not join."); }
    }
}
