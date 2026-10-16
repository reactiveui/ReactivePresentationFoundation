using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;

namespace DispatcherOperationEventsPlan;

public static class Caller
{
    public static int Control()
    {
        new FrameworkElement().VerifyAccess();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var called = 0;
        var success = dispatcher.InvokeAsync(() => called++);
        if (success.Wait(TimeSpan.FromSeconds(2)) != DispatcherOperationStatus.Completed || called != 1 || !success.Task.IsCompletedSuccessfully) return 0;

        var failure = new InvalidOperationException("Frozen task-only callback failure.");
        var faulted = dispatcher.InvokeAsync(() => throw failure);
        if (faulted.Wait(TimeSpan.FromSeconds(2)) != DispatcherOperationStatus.Completed || !faulted.Task.IsFaulted || !ReferenceEquals(faulted.Task.Exception?.InnerException, failure)) return 0;

        var aborted = dispatcher.InvokeAsync(() => called++);
        if (!aborted.Abort() || aborted.Abort() || aborted.Status != DispatcherOperationStatus.Aborted || !aborted.Task.IsCanceled || called != 1) return 0;

        var foreign = dispatcher.InvokeAsync(() => called++);
        var won = false;
        var foreignHadOwnerAccess = true;
        var thread = new Thread(() =>
        {
            foreignHadOwnerAccess = dispatcher.CheckAccess();
            won = foreign.Abort();
        });
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(5))) return 0;
        return won && !foreignHadOwnerAccess && foreign.Status == DispatcherOperationStatus.Aborted && foreign.Task.IsCanceled && called == 1 ? 31 : 0;
    }

    public static int SubscribeEvents()
    {
        if (Control() != 31) return 0;
        var operation = Dispatcher.CurrentDispatcher.InvokeAsync(() => { });
        AttachAndRemove(operation);
        return operation.Abort() ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AttachAndRemove(DispatcherOperation operation)
    {
        EventHandler handler = static (sender, args) => { };
        operation.Completed += handler;
        operation.Completed -= handler;
        operation.Aborted += handler;
        operation.Aborted -= handler;
    }
}
