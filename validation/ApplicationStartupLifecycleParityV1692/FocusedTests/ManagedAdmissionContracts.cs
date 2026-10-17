using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

// Exercises the published IPresentationHostFactory seam, not native host parity.
[NotInParallel]
public sealed class ManagedAdmissionContracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();

    [Test]
    [Arguments(0)] // Run() + preassigned
    [Arguments(1)] // Run(null) + preassigned
    [Arguments(2)] // adopt explicit
    [Arguments(3)] // separate explicit
    [Arguments(4)] // factory
    [Arguments(5)] // factory assigns different MainWindow
    [Arguments(6)] // visible preassigned
    public void BlockingWindowSelection(int scenario) => Owner(() =>
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var factory = new Hosts();
        PresentationRuntime.HostFactory = factory;
        var primary = new Window();
        var supplied = new Window();
        var resolved = new Window();
        var lookups = 0;
        app.StartupUri = new("page", UriKind.Relative);
        app.RegisterPage("page", () => { lookups++; if (scenario == 5) app.MainWindow = primary; return resolved; });
        if (scenario is 0 or 1 or 3 or 6) app.MainWindow = primary;
        if (scenario == 6) { PresentationRuntime.ActivateApplication(app); primary.Show(); }
        var expected = scenario switch { 2 or 3 => supplied, 4 or 5 => resolved, _ => primary };
        var starts = 0;
        app.Startup += (_, _) =>
        {
            starts++;
            Check(expected.IsVisible == (scenario == 6), "startup precedes default visibility");
            Check(lookups == 0, "startup precedes URI factory");
        };
        factory.Frame = () =>
        {
            Check(starts == 1, "startup before managed host frame");
            Check(expected.IsVisible && factory.Created.Contains(expected), "selected window shown");
            Check(ReferenceEquals(app.MainWindow, scenario == 2 ? supplied : scenario == 4 ? resolved : primary), "main window adoption/preservation");
            Check(lookups == (scenario is 4 or 5 ? 1 : 0), "factory skipped for existing window");
            app.Shutdown(47);
        };
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        Check((scenario == 0 ? app.Run() : app.Run(scenario is 2 or 3 ? supplied : null!)) == 47, "blocking result");
        Check(ReferenceEquals(prior, SynchronizationContext.Current) && app.Dispatcher.HasShutdownFinished, "blocking cleanup");
        Check(factory.Shows == 1, "visible window Show idempotence");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void BlockingFailurePreservesOriginal(bool activation) => Owner(() =>
    {
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        var first = new Exception("first");
        app.RegisterPage("page", () => throw first);
        app.Exit += (_, _) => throw new Exception("exit");
        app.Dispatcher.ShutdownStarted += (_, _) => throw new Exception("dispatcher");
        using var observer = ObserveActivation(() => { if (activation) throw first; });
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        Check(ReferenceEquals(Capture(() => app.Run()), first), "blocking original failure");
        Check(ReferenceEquals(prior, SynchronizationContext.Current) && app.Dispatcher.HasShutdownFinished, "blocking failure cleanup");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void ActivationHasContextAndRejectsReentry(bool external) => Owner(() =>
    {
        var app = new Application();
        var calls = 0;
        using var observer = ObserveActivation(() =>
        {
            calls++;
            var context = SynchronizationContext.Current;
            Check(context is DispatcherSynchronizationContext, "context before activation");
            Check(Capture(() => app.Run(new Window())) is InvalidOperationException, "recursive Run rejected");
            Check(Capture(() => PresentationRuntime.StartExternalApplication(app)) is InvalidOperationException, "recursive external rejected");
            Check(ReferenceEquals(context, SynchronizationContext.Current) && app.MainWindow is null, "reentry unchanged");
        });
        if (external) { using var session = PresentationRuntime.StartExternalApplication(app); session.Shutdown(7); }
        else { app.Dispatcher.BeginInvoke(() => app.Shutdown(7)); Check(app.Run() == 7, "Run exit"); }
        Check(calls == 1, "one activation");
    });

    [Test] public void FailedExternalActivationRestoresContext() => Owner(() =>
    {
        var app = new Application();
        var first = new Exception("activation");
        app.Exit += (_, _) => throw new Exception("exit");
        app.Dispatcher.ShutdownStarted += (_, _) => throw new Exception("dispatcher");
        var prior = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(prior);
        using var observer = ObserveActivation(() => { Check(SynchronizationContext.Current is DispatcherSynchronizationContext, "activation context"); throw first; });
        Check(ReferenceEquals(Capture(() => PresentationRuntime.StartExternalApplication(app)), first), "activation first failure");
        Check(ReferenceEquals(prior, SynchronizationContext.Current) && app.Dispatcher.HasShutdownFinished, "failed start cleanup");
    });

    [Test] public void ForeignWindowRejectedBeforeAdmission() => Owner(() =>
    {
        var app = new Application();
        Window? foreign = null;
        var thread = new Thread(() => foreign = new Window()); thread.Start(); Check(thread.Join(5000), "foreign window deadline");
        var prior = SynchronizationContext.Current;
        Check(Capture(() => app.Run(foreign!)) is InvalidOperationException, "foreign window rejected");
        Check(app.MainWindow is null && ReferenceEquals(prior, SynchronizationContext.Current), "preflight unchanged");
        using var session = PresentationRuntime.StartExternalApplication(app);
        Check(session.Pump(), "preflight did not consume admission");
    });

    [Test] public void ExternalFactoryShowAndFrameFailure() => Owner(() =>
    {
        var app = new Application { StartupUri = new("page", UriKind.Relative) };
        var factory = new Hosts(); PresentationRuntime.HostFactory = factory;
        var window = new Window(); app.RegisterPage("page", () => window);
        using var session = PresentationRuntime.StartExternalApplication(app);
        Check(session.Pump() && window.IsVisible && ReferenceEquals(window, app.MainWindow), "external factory show");
        var first = new Exception("frame"); factory.Frame = () => throw first;
        app.Exit += (_, _) => throw new Exception("exit");
        Check(ReferenceEquals(Capture(() => session.Pump()), first), "frame first failure");
        Check(!session.Pump() && session.Dispatcher.HasShutdownFinished, "frame failure disposed");
    });

    private static Exception? Capture(Action action) { try { action(); return null; } catch (Exception ex) { return ex; } }
    private static void Check(bool value, string contract) { if (!value) throw new InvalidOperationException(contract); }
    // Internal event is observed only; no fields/branches/lifecycle implementations are replaced.
    private static IDisposable ObserveActivation(Action action)
    {
        var changed = typeof(ResourceDictionary).GetEvent("Changed", BindingFlags.Static | BindingFlags.NonPublic)!;
        EventHandler handler = (_, _) => action();
        changed.GetAddMethod(true)!.Invoke(null, new object[] { handler });
        return new Detach(() => changed.GetRemoveMethod(true)!.Invoke(null, new object[] { handler }));
    }
    private sealed class Detach(Action action) : IDisposable { public void Dispose() => action(); }
    private static void Owner(Action action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var saved = current.GetValue(null); var factory = PresentationRuntime.HostFactory; current.SetValue(null, null);
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } finally { try { Dispatcher.CurrentDispatcher.InvokeShutdown(); } catch (Exception ex) { failure ??= ex; } } }) { IsBackground = true };
        thread.Start(); Check(thread.Join(TimeSpan.FromSeconds(20)), "owner deadline");
        current.SetValue(null, saved); PresentationRuntime.HostFactory = factory;
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
    private sealed class Hosts : IPresentationHostFactory
    {
        public readonly List<Window> Created = new(); public Action? Frame; public int Shows;
        public IWindowHost Create(Window window) { Created.Add(window); return new Host(this); }
    }
    private sealed class Host(Hosts owner) : IWindowHost
    {
        public bool IsOpen { get; private set; } public bool Topmost { get; set; }
        public void Show() { IsOpen = true; owner.Shows++; }
        public void Pump() => owner.Frame?.Invoke();
        public void Invalidate() { }
        public void Dispose() => IsOpen = false;
    }
}
