using System.ComponentModel;
using System.Runtime.ExceptionServices;
using RPF.Threading;

namespace RPF.Validation.DispatcherBeginInvokeShutdown;

public sealed class ShutdownTests
{
    [Test]
    public void EveryActivePriorityQueuesAndShutsDown() => OnOwner(() =>
    {
        for (var value = (int)DispatcherPriority.SystemIdle; value <= (int)DispatcherPriority.Send; value++)
        {
            var dispatcher = new Dispatcher();
            var events = new List<string>();
            dispatcher.ShutdownStarted += (_, _) =>
            {
                Check(dispatcher.CheckAccess() && !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished);
                events.Add("started");
            };
            dispatcher.ShutdownFinished += (_, _) => events.Add("finished");
            dispatcher.BeginInvokeShutdown((DispatcherPriority)value);
            Check(!dispatcher.HasShutdownStarted && events.Count == 0);
            dispatcher.Pump();
            Check(dispatcher.HasShutdownFinished && events.SequenceEqual(["started", "finished"]));
        }
    });

    [Test]
    public void PriorityAndFifoControlShutdownOrdering() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        var order = new List<string>();
        var lower = dispatcher.BeginInvoke(() => order.Add("lower"), DispatcherPriority.Background);
        _ = dispatcher.BeginInvoke(() => order.Add("before"), DispatcherPriority.Normal);
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        var after = dispatcher.BeginInvoke(() => order.Add("after"), DispatcherPriority.Normal);
        _ = dispatcher.BeginInvoke(() => order.Add("higher"), DispatcherPriority.Send);
        dispatcher.ShutdownStarted += (_, _) => order.Add("shutdown");
        dispatcher.Pump();
        Check(order.SequenceEqual(["higher", "before", "shutdown"]));
        Check(lower.Status == DispatcherOperationStatus.Aborted && after.Status == DispatcherOperationStatus.Aborted);
        Check(lower.Task.IsCanceled && after.Task.IsCanceled);
    });

    [Test]
    public void InactiveNeverRunsUntilOtherShutdownCancelsIt() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Inactive);
        var ran = false;
        _ = dispatcher.BeginInvoke(() => ran = true);
        dispatcher.Pump();
        dispatcher.Pump();
        Check(ran && !dispatcher.HasShutdownStarted);
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        dispatcher.Pump();
        Check(dispatcher.HasShutdownFinished);
    });

    [Test]
    public void InvalidPrioritiesValidateBeforeQueueAndShutdownRejection() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        foreach (var value in new[] { int.MinValue, -2, -1, 11, int.MaxValue })
        {
            var error = Throws<InvalidEnumArgumentException>(() => dispatcher.BeginInvokeShutdown((DispatcherPriority)value));
            Check(error.ParamName == "priority");
        }

        dispatcher.Pump();
        Check(!dispatcher.HasShutdownStarted);
        var events = 0;
        var posted = 0;
        dispatcher.ShutdownStarted += (_, _) => events++;
        dispatcher.ShutdownFinished += (_, _) => events++;
        dispatcher.Hooks.OperationPosted += (_, _) => posted++;
        dispatcher.InvokeShutdown();
        Check(Throws<InvalidEnumArgumentException>(() => dispatcher.BeginInvokeShutdown(DispatcherPriority.Invalid)).ParamName == "priority");
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        dispatcher.Pump();
        Check(events == 2 && posted == 0);
    });

    [Test]
    public void ForeignThreadCanQueueButOnlyOwnerExecutes() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        var owner = Environment.CurrentManagedThreadId;
        var eventThread = -1;
        dispatcher.ShutdownStarted += (_, _) => eventThread = Environment.CurrentManagedThreadId;
        Exception? failure = null;
        var foreign = new Thread(() =>
        {
            try { dispatcher.BeginInvokeShutdown(DispatcherPriority.Send); }
            catch (Exception error) { failure = error; }
        });
        foreign.Start();
        Check(foreign.Join(TimeSpan.FromSeconds(5)));
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        Check(!dispatcher.HasShutdownStarted && eventThread == -1);
        dispatcher.Pump();
        Check(eventThread == owner && dispatcher.HasShutdownFinished);
    });

    [Test]
    public void ProcessingSuppressionPreservesQueuedShutdown() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        using (dispatcher.DisableProcessing())
        {
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
            _ = Throws<InvalidOperationException>(dispatcher.Pump);
            Check(!dispatcher.HasShutdownStarted);
        }

        dispatcher.Pump();
        Check(dispatcher.HasShutdownFinished);
    });

    [Test]
    public void LifetimeProtectionIsCheckedWhenShutdownExecutes() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        using (DispatcherLifetime.PreventShutdown(dispatcher))
        {
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
            _ = Throws<InvalidOperationException>(dispatcher.Pump);
            Check(!dispatcher.HasShutdownStarted);
        }

        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        dispatcher.Pump();
        Check(dispatcher.HasShutdownFinished);
    });

    [Test]
    public void DuplicateRequestsAbortAndShutdownEventsRejectNewRequests() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        var starts = 0;
        dispatcher.ShutdownStarted += (_, _) =>
        {
            starts++;
            _ = Throws<InvalidOperationException>(() => dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal));
        };
        dispatcher.ShutdownFinished += (_, _) =>
            _ = Throws<InvalidOperationException>(() => dispatcher.BeginInvokeShutdown(DispatcherPriority.Inactive));
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
        dispatcher.Pump();
        Check(starts == 1 && dispatcher.HasShutdownFinished);
    });

    [Test]
    public void ShutdownFailureStillReclaimsQueue() => OnOwner(() =>
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("shutdown event failure");
        dispatcher.ShutdownStarted += (_, _) => throw expected;
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        var pending = dispatcher.BeginInvoke(() => throw new InvalidOperationException("must be aborted"));
        Check(ReferenceEquals(Throws<InvalidOperationException>(dispatcher.Pump), expected));
        Check(dispatcher.HasShutdownFinished && pending.Status == DispatcherOperationStatus.Aborted);
    });

    [Test]
    public void QueuedShutdownStopsFrame() => OnOwner(() =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
        Dispatcher.Run();
        Check(dispatcher.HasShutdownFinished);
    });

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Dispatcher shutdown behavior failed.");
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    private static void OnOwner(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception error) { failure = error; }
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)));
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
