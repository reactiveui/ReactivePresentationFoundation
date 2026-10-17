// PRIVATE PROPOSAL ONLY: not compiled or executed. Requires proposed Application.cs.
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class ApplicationStartupTests
{
    [Test]
    public Task AccessorsAndVirtualRaiseEnforceOwnerAndPassNull() => OnOwner(() =>
    {
        var app = new ProbeApplication();
        var calls = 0;
        StartupEventHandler handler = (sender, args) =>
        {
            Require(ReferenceEquals(sender, app) && args is null, "null and sender preserved");
            calls++;
        };
        app.Startup += null!;
        app.Startup -= null!;
        app.Startup += handler;
        app.Raise(null!);
        app.Startup -= handler;
        app.Raise(null!);
        Require(calls == 1, "remove and no-subscriber raise");
        OnForeign(() =>
        {
            Require(Capture(() => app.Startup += handler) is InvalidOperationException, "foreign add");
            Require(Capture(() => app.Startup -= handler) is InvalidOperationException, "foreign remove");
            Require(Capture(() => app.Raise(null!)) is InvalidOperationException, "foreign raise");
        });
        app.Dispatcher.InvokeShutdown();
    });

    [Test]
    public Task RaiseSnapshotsSubscribers() => OnOwner(() =>
    {
        var app = new ProbeApplication();
        var order = new List<string>();
        StartupEventHandler second = (_, _) => order.Add("second");
        StartupEventHandler third = (_, _) => order.Add("third");
        app.Startup += (_, _) => { order.Add("first"); app.Startup -= second; app.Startup += third; };
        app.Startup += second;
        app.Raise(null!);
        Require(order.SequenceEqual(new[] { "first", "second" }), "invocation snapshot");
        order.Clear();
        app.Raise(null!);
        Require(order.SequenceEqual(new[] { "first", "third" }), "next invocation sees mutations");
        app.Dispatcher.InvokeShutdown();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task StartupIsQueuedOnceInConstructorFifoAndHostContext(bool external) => OnOwner(() =>
    {
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        var order = new List<string>();
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.BeginInvoke(() => order.Add("earlier-send"), DispatcherPriority.Send);
        var app = new Application();
        app.Startup += (sender, args) =>
        {
            Require(ReferenceEquals(sender, app) && ReferenceEquals(Application.Current, app), "published identity");
            Require(SynchronizationContext.Current is DispatcherSynchronizationContext, "host context");
            Require(args.Args.SequenceEqual(Environment.GetCommandLineArgs().Skip(1)), "real argument retrieval");
            Require(ReferenceEquals(args.Args, args.Args), "cached argument array");
            order.Add("startup");
        };
        dispatcher.BeginInvoke(() => order.Add("later-send"), DispatcherPriority.Send);
        dispatcher.BeginInvoke(() => { order.Add("normal"); app.Shutdown(19); });
        if (external)
        {
            using var session = PresentationRuntime.StartExternalApplication(app);
            Require(order.Count == 0, "external Start does not pump");
            Require(!session.Pump() && !session.Pump(), "first pump runs startup and shutdown, no replay");
            Require(session.ExitCode == 19, "external exit");
        }
        else
        {
            Require(app.Run() == 19, "Run exit");
        }

        Require(order.SequenceEqual(new[] { "earlier-send", "startup", "later-send", "normal" }), "constructor FIFO and priority");
        Require(ReferenceEquals(prior, SynchronizationContext.Current), "context restored");
    });

    [Test]
    public Task DerivedConstructorPumpCannotRaiseStartupAndOtherInactiveAppsStayDormant() => OnOwner(() =>
    {
        var app = new PumpingApplication();
        var unused = new PumpingApplication();
        Require(app.Calls == 0 && unused.Calls == 0, "construction pumps cannot raise startup");
        app.Startup += (_, _) => Require(app.Constructed, "derived construction complete");
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(app.Calls == 0 && unused.Calls == 0, "Start remains deferred");
        Require(session.Pump(), "headless session stays live");
        Require(app.Calls == 1 && unused.Calls == 0, "only admitted app activated");
        Require(session.Pump() && app.Calls == 1, "second headless frame no replay");
        session.Shutdown(0);
    });

    [Test]
    public Task ShutdownBeforeFirstPumpSuppressesStartupAndDefault() => OnOwner(() =>
    {
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        app.Startup += (_, _) => throw new InvalidOperationException("startup must be skipped");
        app.RegisterPage("page", () => throw new InvalidOperationException("factory must be skipped"));
        using var session = PresentationRuntime.StartExternalApplication(app);
        app.Shutdown(7);
        Require(!session.Pump(), "prior shutdown suppresses pending startup");
        Require(session.ExitCode == 7, "committed exit code");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task HandlerShutdownSuppressesUriAndExplicitWindowShow(bool explicitWindow) => OnOwner(() =>
    {
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        var window = new Window();
        var calls = 0;
        app.RegisterPage("page", () => throw new InvalidOperationException("URI resolution after shutdown"));
        app.Startup += (_, _) => { calls++; Require(!window.IsVisible, "explicit window deferred"); app.Shutdown(23); };
        Require(app.Run(explicitWindow ? window : null!) == 23, "startup shutdown exit");
        Require(calls == 1 && !window.IsVisible, "no explicit Show after shutdown");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task OverrideWithoutBaseStillPerformsDefaultUnlessFlagChanges(bool cancelDefault) => OnOwner(() =>
    {
        var app = new OverrideApplication { CancelDefault = cancelDefault, StartupUri = new("page", UriKind.Relative) };
        var factoryCalls = 0;
        app.Startup += (_, _) => throw new InvalidOperationException("base omitted");
        app.RegisterPage("page", () => { factoryCalls++; app.Shutdown(29); return new Window(); });
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(session.Pump() == cancelDefault, "default conditional");
        Require(app.Calls == 1 && factoryCalls == (cancelDefault ? 0 : 1), "omitting base does not cancel default");
        if (cancelDefault) { session.Shutdown(0); }
        else { Require(!app.MainWindow.IsVisible, "factory shutdown suppresses Show"); }
    });

    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public Task StartupThrowUsesLegacyRouteSkipsDefaultAndNeverReplays(bool external, bool handled) => OnOwner(() =>
    {
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        var expected = new InvalidOperationException("startup failure");
        var starts = 0;
        var routes = 0;
        app.RegisterPage("page", () => throw new InvalidOperationException("must skip default after throw"));
        app.Startup += (_, _) => { starts++; throw expected; };
        app.Dispatcher.UnhandledException += (_, args) =>
        {
            Require(ReferenceEquals(args.Exception, expected), "original exception routed");
            routes++;
            args.Handled = handled;
        };
        if (external)
        {
            using var session = PresentationRuntime.StartExternalApplication(app);
            if (handled)
            {
                Require(session.Pump() && session.Pump(), "handled failure leaves headless host alive");
                session.Shutdown(0);
            }
            else
            {
                Require(ReferenceEquals(Capture(() => session.Pump()), expected), "unhandled exception escapes");
                Require(!session.Pump(), "failed session disposed");
            }
        }
        else
        {
            if (handled) { app.Dispatcher.BeginInvoke(() => app.Shutdown(0)); }
            var failure = Capture(() => app.Run());
            Require(handled ? failure is null : ReferenceEquals(failure, expected), "Run failure identity");
        }

        Require(starts == 1 && routes == 1, "single attempt and legacy exception route");
        Require(ReferenceEquals(prior, SynchronizationContext.Current), "failure context restored");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ActivationNotificationsFinishBeforeStartupBecomesEligible(bool failActivation) => OnOwner(() =>
    {
        var app = new Application();
        var starts = 0;
        var notices = 0;
        var expected = new InvalidOperationException("activation failure");
        app.Startup += (_, _) => { Require(notices > 0, "activation completed first"); starts++; };
        var invalidating = typeof(ResourceDictionary).GetEvent("Invalidating", BindingFlags.NonPublic | BindingFlags.Static)!;
        EventHandler handler = (_, _) =>
        {
            notices++;
            Require(SynchronizationContext.Current is DispatcherSynchronizationContext, "activation host context");
            app.Dispatcher.Pump();
            Require(starts == 0, "activation reentrant pump cannot run startup");
            if (failActivation) { throw expected; }
        };
        invalidating.GetAddMethod(true)!.Invoke(null, new object[] { handler });
        ApplicationSession? session = null;
        try
        {
            var failure = Capture(() => session = PresentationRuntime.StartExternalApplication(app));
            Require(failActivation ? ReferenceEquals(failure, expected) : failure is null, "activation failure identity");
        }
        finally
        {
            invalidating.GetRemoveMethod(true)!.Invoke(null, new object[] { handler });
        }

        Require(starts == 0 && notices > 0, "no startup before return");
        if (session is not null)
        {
            using (session)
            {
                Require(session.Pump() && starts == 1, "first frame startup");
                session.Shutdown(0);
            }
        }
        else
        {
            Require(app.Dispatcher.HasShutdownFinished, "failed activation cleanup");
        }
    });

    [Test]
    public Task RejectedHostReuseDoesNotReplayStartup() => OnOwner(() =>
    {
        var app = new Application();
        var starts = 0;
        app.Startup += (_, _) => starts++;
        using var session = PresentationRuntime.StartExternalApplication(app);
        Require(session.Pump() && starts == 1, "first startup");
        Require(Capture(() => app.Run()) is InvalidOperationException, "Run reuse rejected");
        Require(Capture(() => PresentationRuntime.StartExternalApplication(app)) is InvalidOperationException, "session reuse rejected");
        Require(session.Pump() && starts == 1, "no replay after rejected reuse");
        session.Shutdown(0);
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ConstructorRejectsPublishedApplicationOrRetiredDispatcher(bool retired) => OnOwner(() =>
    {
        var app = new Application();
        if (retired) { app.Dispatcher.InvokeShutdown(); }
        else { PresentationRuntime.ActivateApplication(app); }
        Require(Capture(() => new Application()) is InvalidOperationException, "constructor preconditions");
        app.Dispatcher.InvokeShutdown();
    });

    [Test]
    public Task ExplicitPriorityHookPumpCanRunStartupBeforeExternalStartReturns() => OnOwner(() =>
    {
        var app = new Application();
        var returned = false;
        var starts = 0;
        app.Startup += (_, _) =>
        {
            Require(!returned, "explicit hook pump reenters Start");
            Require(SynchronizationContext.Current is DispatcherSynchronizationContext, "installed host context");
            starts++;
        };
        DispatcherHookEventHandler hook = (_, e) =>
        {
            if (e.Operation.Priority == DispatcherPriority.Send) app.Dispatcher.Pump();
        };
        app.Dispatcher.Hooks.OperationPriorityChanged += hook;
        ApplicationSession session;
        try { session = PresentationRuntime.StartExternalApplication(app); }
        finally { app.Dispatcher.Hooks.OperationPriorityChanged -= hook; }
        returned = true;
        using (session)
        {
            Require(starts == 1 && session.Pump() && starts == 1, "real operation completes once");
            session.Shutdown(0);
        }
    });

    private sealed class ProbeApplication : Application
    {
        public void Raise(StartupEventArgs args) => base.OnStartup(args);
    }

    private sealed class PumpingApplication : Application
    {
        public PumpingApplication() { Dispatcher.Pump(); Constructed = true; }
        public bool Constructed { get; }
        public int Calls { get; private set; }
        protected override void OnStartup(StartupEventArgs e)
        {
            Require(Constructed, "startup during construction");
            Calls++;
            base.OnStartup(e);
        }
    }

    private sealed class OverrideApplication : Application
    {
        public bool CancelDefault { get; init; }
        public int Calls { get; private set; }
        protected override void OnStartup(StartupEventArgs e)
        {
            Calls++;
            if (CancelDefault)
            {
                typeof(StartupEventArgs).GetProperty("PerformDefaultAction", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(e, false);
            }
        }
    }

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }

    private static void Require(bool condition, string contract)
    {
        if (!condition) { throw new InvalidOperationException(contract); }
    }

    private static void OnForeign(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception exception) { failure = exception; } }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(TimeSpan.FromSeconds(15)), "foreign thread joined");
        if (failure is not null) { throw failure; }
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
        finally { if (thread.Join(TimeSpan.FromSeconds(15))) { current.SetValue(null, previous); } }
    }
}
