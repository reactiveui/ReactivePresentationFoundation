using System.Windows.Threading;

namespace ParityContinuation;

public static class SupplementalCalls
{
    public static int DispatchWithoutFrame()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var background = new DispatcherSynchronizationContext(dispatcher: dispatcher, priority: DispatcherPriority.Background);
        var normal = new DispatcherSynchronizationContext(dispatcher);
        _ = new DispatcherSynchronizationContext();
        var order = new List<int>();
        background.Send(state => order.Add((int)state!), 0);
        background.Post(state => order.Add((int)state!), 2);
        normal.Post(state => order.Add((int)state!), 1);
        background.CreateCopy().Post(state => order.Add((int)state!), 3);
        var sentinel = dispatcher.InvokeAsync(() => order.Add(4), DispatcherPriority.ApplicationIdle);
        return sentinel.Wait() == DispatcherOperationStatus.Completed
            && order.SequenceEqual(new[] { 0, 1, 2, 3, 4 }) ? 31 : 1;
    }
}
