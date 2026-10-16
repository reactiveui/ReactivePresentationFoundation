using System.Windows.Threading;
namespace RPF.Validation.DispatcherSynchronizationContextParity;
public static class CanonicalCaller
{
    public static string Exercise(Dispatcher dispatcher)
    {
        var trace = new List<string>();
        var context = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background);
        context.Send(value => trace.Add((string)value!), "send");
        context.Post(value => trace.Add((string)value!), "post");
        var copy = context.CreateCopy();
        copy.Post(value => trace.Add((string)value!), "copy");
        dispatcher.Invoke(() => trace.Add("barrier"), DispatcherPriority.SystemIdle);
        using var first = new ManualResetEvent(false);
        using var second = new ManualResetEvent(true);
        var handles = new[] { first.SafeWaitHandle.DangerousGetHandle(), second.SafeWaitHandle.DangerousGetHandle() };
        if (context.Wait(handles, false, 0) != 1) throw new InvalidOperationException("WaitAny index.");
        if (context.Wait(handles, true, 0) != WaitHandle.WaitTimeout) throw new InvalidOperationException("WaitAll timeout.");
        first.Set();
        if (context.Wait(handles, true, 0) != 0) throw new InvalidOperationException("WaitAll signal.");
        if (!context.IsWaitNotificationRequired() || !copy.IsWaitNotificationRequired()) throw new InvalidOperationException("Wait notification is required.");
        trace.Add("wait-any/all");
        return string.Join(',', trace);
    }
}
