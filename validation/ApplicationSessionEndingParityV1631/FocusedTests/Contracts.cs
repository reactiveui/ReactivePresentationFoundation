using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Threading;
using static ApplicationSessionEndingReferenceCaller;

[NotInParallel]
public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Subscribers() => OnOwner(Subscriptions);
    [Test] public void OverrideDispatch() => OnOwner(Overrides);
    [Test] public void ForeignAccess() => OnOwner(Affinity);

    [Test] public void RaisingAloneNeverShutsDown() => OnOwner(() =>
    {
        var app = new Probe();
        var exits = 0;
        app.Exit += (_, _) => exits++;
        var args = Args(ReasonSessionEnding.Shutdown);
        app.Raise(args);
        app.SessionEnding += (_, e) => e.Cancel = true;
        app.Raise(args);
        Check(args.Cancel, "handler cancellation retained");
        Check(exits == 0 && !app.Dispatcher.HasShutdownStarted, "raiser does not initiate shutdown");
        Check(!(bool)typeof(Application).GetProperty("IsShutdown", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(app)!, "application remains live");
        app.Shutdown();
        Check(exits == 1, "later explicit shutdown works");
    });

    [Test] public void CapturedInvocationListSurvivesRemoval() => OnOwner(() =>
    {
        var app = new Probe();
        var calls = 0;
        SessionEndingCancelEventHandler later = (_, _) => calls++;
        app.SessionEnding += (_, _) => app.SessionEnding -= later;
        app.SessionEnding += later;
        app.Raise(Args(ReasonSessionEnding.Logoff));
        Check(calls == 1, "captured invocation list");
        app.Raise(Args(ReasonSessionEnding.Logoff));
        Check(calls == 1, "subsequent raise observes removal");
    });

    // Only test isolation resets the singleton; all event/dispatcher behavior is production code.
    private static void OnOwner(Action action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception error) { failure = error; }
            finally
            {
                try { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
                catch (Exception error) { failure ??= error; }
            }
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(15)), "owner deadline");
        current.SetValue(null, previous);
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
