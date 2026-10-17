// Proposed focused tests; no native host substitution and no runtime claims.
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class StartupAdmissionTests
{
    [Test]
    public Task HeadlessExternalSessionRemainsLiveUntilExplicitShutdown() => OnOwner(() =>
    {
        var app = new Application();
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(session.Pump(), "headless session remains live");
        Require(ReferenceEquals(session.Dispatcher, app.Dispatcher), "owner dispatcher retained");
        app.Shutdown(31);
        session.Shutdown(99);
        Require(session.ExitCode == 31, "already committed exit code retained");
    });

    [Test]
    public Task ForeignExternalHostLeavesCallerAndOwnerUntouched() => OnOwner(() =>
    {
        var app = new Application();
        Exception? observed = null;
        var foreign = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var context = new SynchronizationContext();
                SynchronizationContext.SetSynchronizationContext(context);
                var called = false;
                var queued = dispatcher.BeginInvoke(() => called = true);
                Require(Capture(() => PresentationRuntime.StartExternalApplication(app)) is InvalidOperationException, "foreign owner rejected");
                Require(ReferenceEquals(context, SynchronizationContext.Current), "caller context untouched");
                Require(!dispatcher.HasShutdownStarted && !called && queued.Status == DispatcherOperationStatus.Pending, "caller dispatcher untouched");
                dispatcher.InvokeShutdown();
            }
            catch (Exception exception) { observed = exception; }
        }) { IsBackground = true };
        foreign.Start();
        Require(foreign.Join(TimeSpan.FromSeconds(15)), "foreign caller completed");
        if (observed is not null) { throw observed; }
        Require(!app.Dispatcher.HasShutdownStarted, "owner dispatcher untouched");
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(session.Pump(), "foreign failure did not consume admission");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task HeadlessHostUsesRealQueueAndRestoresContext(bool external) => OnOwner(() =>
    {
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        var app = new Application();
        var called = false;
        app.Dispatcher.BeginInvoke(() =>
        {
            Require(SynchronizationContext.Current is DispatcherSynchronizationContext, "callback context");
            called = true;
            app.Shutdown(17);
        });
        if (external)
        {
            using var session = PresentationRuntime.StartExternalApplication(app);
            Require(!called, "no inline pump");
            Require(!session.Pump(), "shutdown ends frames");
            Require(session.ExitCode == 17, "external exit code");
            Require(!session.Pump(), "disposed pump");
        }
        else
        {
            Require(app.Run(null!) == 17, "null Run window/headless exit code");
        }

        Require(called, "queued callback executed");
        Require(ReferenceEquals(SynchronizationContext.Current, prior), "context restored");
        Require(app.Dispatcher.HasShutdownFinished, "dispatcher retired");
    });

    [Test]
    public Task DefaultResolutionIsDeferredAtSendPriorityAndCanShutdown() => OnOwner(() =>
    {
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        var order = new List<string>();
        app.RegisterPage("page", () =>
        {
            Require(SynchronizationContext.Current is DispatcherSynchronizationContext, "factory context");
            order.Add("factory");
            app.Shutdown(23);
            return new Window();
        });
        app.Dispatcher.BeginInvoke(() => order.Add("normal"));
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(order.Count == 0 && app.MainWindow is null, "resolution deferred");
        Require(!session.Pump(), "factory shutdown ends session");
        Require(order.SequenceEqual(new[] { "factory", "normal" }), "Send priority precedes Normal");
        Require(!app.MainWindow!.IsVisible, "shutdown prevents default Show");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task RepeatedHostIsRejectedWithoutMutatingActiveContext(bool blockingAttempt) => OnOwner(() =>
    {
        var app = new Application();
        using var session = PresentationRuntime.StartExternalApplication(app);
        var context = SynchronizationContext.Current;
        var original = new Window();
        app.MainWindow = original;
        var candidate = new Window();
        var failure = Capture(() =>
        {
            if (blockingAttempt)
            {
                app.Run(candidate);
            }
            else
            {
                PresentationRuntime.StartExternalApplication(app);
            }
        });
        Require(failure is InvalidOperationException, "repeat rejected");
        Require(ReferenceEquals(app.MainWindow, original), "main window preserved");
        Require(ReferenceEquals(context, SynchronizationContext.Current), "active context preserved");
        Require(!session.Dispatcher.HasShutdownStarted, "active dispatcher untouched");
        session.Shutdown(0); // Also executes queued default work after shutdown: no window host needed.
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task DeadApplicationOrDispatcherIsRejectedBeforeContextMutation(bool deadDispatcher) => OnOwner(() =>
    {
        var app = new Application();
        var context = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(context);
        if (deadDispatcher)
        {
            app.Dispatcher.InvokeShutdown();
        }
        else
        {
            app.Shutdown();
        }

        Require(Capture(() => PresentationRuntime.StartExternalApplication(app)) is InvalidOperationException, "external rejected");
        Require(Capture(() => app.Run()) is InvalidOperationException, "blocking rejected");
        Require(ReferenceEquals(context, SynchronizationContext.Current), "rejection context preserved");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task PumpFailureSurvivesExitAndDispatcherCleanupFailures(bool missingPage) => OnOwner(() =>
    {
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        var app = new Application { StartupUri = new("missing", UriKind.Relative) };
        var original = new InvalidOperationException("factory first");
        if (!missingPage)
        {
            app.RegisterPage("missing", () => throw original);
        }

        app.Exit += (_, _) => throw new InvalidOperationException("exit second");
        app.Dispatcher.ShutdownStarted += (_, _) => throw new InvalidOperationException("dispatcher third");
        using var session = PresentationRuntime.StartExternalApplication(app);
        var failure = Capture(() => session.Pump());
        Require(missingPage ? failure?.Message.Contains("No compiled page") == true : ReferenceEquals(failure, original), "startup failure preserved");
        Require(app.Dispatcher.HasShutdownFinished, "cleanup completed");
        Require(ReferenceEquals(SynchronizationContext.Current, prior), "failure context restored");
        Require(!session.Pump(), "failed session disposed");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task DisposeOrShutdownPreservesFirstFailureAndRespectsReplacementContext(bool shutdown) => OnOwner(() =>
    {
        var app = new Application();
        var first = new InvalidOperationException("exit first");
        app.Exit += (_, _) => throw first;
        using var session = PresentationRuntime.StartExternalApplication(app);
        var replacement = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(replacement);
        app.Dispatcher.BeginInvoke(() => throw new InvalidOperationException("queued second"));
        app.Dispatcher.ShutdownFinished += (_, _) => throw new InvalidOperationException("shutdown third");
        var failure = Capture(() =>
        {
            if (shutdown)
            {
                session.Shutdown(29);
            }
            else
            {
                session.Dispose();
            }
        });
        Require(ReferenceEquals(first, failure), "first cleanup failure retained");
        Require(ReferenceEquals(SynchronizationContext.Current, replacement), "replacement context preserved");
        Require(app.Dispatcher.HasShutdownFinished, "dispatcher completed");
    });

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }

    private static void Require(bool condition, string contract)
    {
        if (!condition) { throw new InvalidOperationException(contract); }
    }

    private static async Task OnOwner(Action action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!;
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { action(); completion.SetResult(); }
            catch (Exception exception) { completion.SetException(exception); }
        }) { IsBackground = true };
        thread.Start();
        try { await completion.Task.WaitAsync(TimeSpan.FromSeconds(15)); }
        finally
        {
            if (thread.Join(TimeSpan.FromSeconds(15))) { current.SetValue(null, previous); }
        }
    }
}
