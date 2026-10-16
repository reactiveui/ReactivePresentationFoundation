using System.Windows.Controls;
using System.Windows.Threading;

namespace DispatcherOperationCallbackFixture;

public static class Caller
{
    private delegate object? RuntimeControl(object? arg);

    public static int Control()
    {
        var border = new Border();
        return border.Dispatcher.CheckAccess() ? 31 : 0;
    }

    public static int Direct()
    {
        DispatcherOperationCallback callback = static arg => arg;
        var payload = new object();
        if (!ReferenceEquals(callback(arg: payload), payload) || callback(arg: null) is not null) return 0;
        DispatcherOperationCallback nullResult = static arg => null;
        return nullResult(arg: payload) is null ? 31 : 0;
    }

    public static int Queued()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var payload = new object();
        DispatcherOperationCallback callback = static arg => arg;
        var operation = dispatcher.BeginInvoke(method: callback, args: [payload]);
        var status = operation.Wait(TimeSpan.FromSeconds(1));
        return status == DispatcherOperationStatus.Completed && ReferenceEquals(operation.Result, payload) && operation.Task.IsCompletedSuccessfully ? 31 : 0;
    }

    public static int Abort()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var calls = 0;
        DispatcherOperationCallback callback = arg => { Interlocked.Increment(ref calls); return arg; };
        var operation = dispatcher.BeginInvoke(method: callback, args: [new object()]);
        return operation.Abort() && operation.Status == DispatcherOperationStatus.Aborted && operation.Task.IsCanceled && Volatile.Read(ref calls) == 0 ? 31 : 0;
    }

    public static int AsyncDelegateRuntime()
    {
        DispatcherOperationCallback callback = static arg => arg;
        var beginRejected = false;
        var endRejected = false;
        try { _ = callback.BeginInvoke(null, null, null); }
        catch (PlatformNotSupportedException) { beginRejected = true; }
        try { _ = callback.EndInvoke(null); }
        catch (PlatformNotSupportedException) { endRejected = true; }
        return beginRejected && endRejected ? 31 : 0;
    }

    public static int StandardDelegateControl()
    {
        if (Control() != 31) return 0;
        RuntimeControl callback = static arg => arg;
        var beginRejected = false;
        var endRejected = false;
        try { _ = callback.BeginInvoke(new object(), static result => { }, new object()); }
        catch (PlatformNotSupportedException) { beginRejected = true; }
        try { _ = callback.EndInvoke(Task.CompletedTask); }
        catch (PlatformNotSupportedException) { endRejected = true; }
        return beginRejected && endRejected ? 31 : 0;
    }
}
