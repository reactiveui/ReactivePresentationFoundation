using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using RPF.Validation.DispatcherSynchronizationContextParity;

public sealed class WaitTests
{
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private static void Owner(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception failure) { error = failure; } });
        thread.Start(); Check(thread.Join(TimeSpan.FromSeconds(10)), "Owner bounded completion.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
    [Test]
    public void PublicCallerAndConstructorNotifications() => Owner(() =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var contexts = new[] { new DispatcherSynchronizationContext(), new DispatcherSynchronizationContext(dispatcher), new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background) };
        foreach (var context in contexts)
        {
            Check(context.IsWaitNotificationRequired(), "All public constructors request wait notification.");
            var copy = context.CreateCopy();
            Check(copy is DispatcherSynchronizationContext && !ReferenceEquals(context, copy) && copy.IsWaitNotificationRequired(), "Independent notified copy.");
            var state = new object(); object? observed = null;
            context.Send(value => observed = value, state);
            Check(ReferenceEquals(observed, state), "Send state identity.");
        }
        Check(CanonicalCaller.Exercise(dispatcher) == "send,post,copy,barrier,wait-any/all", "Canonical API caller trace.");
        Check(Throws<ArgumentNullException>(() => _ = new DispatcherSynchronizationContext(null!)).ParamName == "dispatcher", "One-argument constructor validates dispatcher.");
        Check(Throws<ArgumentNullException>(() => contexts[0].Post(null!, null)).ParamName == "d", "Post validates callback.");
        Check(Throws<ArgumentNullException>(() => contexts[0].Send(null!, null)).ParamName == "d", "Send validates callback.");
        Check(Throws<ArgumentNullException>(() => _ = new DispatcherSynchronizationContext(null!, (DispatcherPriority)99)).ParamName == "dispatcher", "Dispatcher validated first.");
        Check(Throws<InvalidEnumArgumentException>(() => _ = new DispatcherSynchronizationContext(dispatcher, (DispatcherPriority)(-2))).ParamName == "priority", "Priority validated.");
    });

    [Test]
    public void WaitHandlesTimeoutSignalAndAutoReset() => Owner(() =>
    {
        var context = new DispatcherSynchronizationContext();
        using var first = new AutoResetEvent(false);
        using var second = new ManualResetEvent(false);
        var handles = new[] { first.SafeWaitHandle.DangerousGetHandle(), second.SafeWaitHandle.DangerousGetHandle() };
        Check(context.Wait(handles, false, 0) == WaitHandle.WaitTimeout, "WaitAny zero timeout.");
        var elapsed = Stopwatch.StartNew();
        Check(context.Wait(handles, true, 20) == WaitHandle.WaitTimeout && elapsed.ElapsedMilliseconds >= 10 && elapsed.Elapsed < TimeSpan.FromSeconds(2), "Finite wait observes timeout.");
        var worker = new Thread(() => { second.Set(); first.Set(); }); worker.Start();
        Check(context.Wait(handles, true, Timeout.Infinite) == 0, "WaitAll waits for actual worker signals.");
        Check(worker.Join(TimeSpan.FromSeconds(2)), "Worker cleanup.");
        Check(context.Wait(handles, false, 0) == 1, "WaitAll consumed the auto-reset signal.");
        second.Reset(); first.Set();
        Check(context.Wait(handles, false, 0) == 0 && context.Wait(handles, false, 0) == WaitHandle.WaitTimeout, "WaitAny consumes auto-reset signal once.");
        Check(Throws<ArgumentNullException>(() => context.Wait(null!, false, 0)) is not null, "Null handles rejected by runtime.");
    });

    [Test]
    public void DisabledProcessingAndInstalledContextDoNotPump() => Owner(() =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var context = new DispatcherSynchronizationContext(dispatcher);
        var ran = false;
        context.Post(_ => ran = true, null);
        using var signal = new ManualResetEvent(false);
        var handles = new[] { signal.SafeWaitHandle.DangerousGetHandle() };
        Check(context.Wait(handles, false, 0) == WaitHandle.WaitTimeout && !ran, "Portable wait leaves the enabled managed queue untouched.");
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            using (dispatcher.DisableProcessing())
            {
                Check(context.Wait(handles, false, 0) == WaitHandle.WaitTimeout && !ran, "Explicit wait does not pump while disabled.");
                Check(!signal.WaitOne(0) && !ran, "Installed notified context does not pump while disabled.");
                var worker = new Thread(() => signal.Set()); worker.Start();
                Check(signal.WaitOne(TimeSpan.FromSeconds(2)) && worker.Join(TimeSpan.FromSeconds(2)) && !ran, "Installed context waits on worker signal without pumping.");
                Check(context.Wait(handles, true, 0) == 0 && !ran, "Signaled wait while disabled.");
            }
        }
        finally { SynchronizationContext.SetSynchronizationContext(previous); }
        dispatcher.Pump(); Check(ran, "Queued callback executes after processing restored.");
    });
}
