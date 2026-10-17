using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using RPF.Presentation;
using static ApplicationExitReferenceCaller;

[NotInParallel]
public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Subscribers() => OnOwner(Subscriptions);
    [Test] public void OverrideDispatch() => OnOwner(Overrides);
    [Test] public void ForeignAccess() => OnOwner(Affinity);

    [Test] public void EmptyShutdown() => OnOwner(() =>
    {
        var app = new Application();
        app.Shutdown();
        app.Shutdown(99);
        Check(Code(app) == 0, "empty shutdown code");
    });

    [Test] public void ReentrantAndRepeatedShutdown() => OnOwner(() =>
    {
        var app = new Application();
        var count = 0;
        app.Exit += (sender, args) =>
        {
            count++;
            Check(ReferenceEquals(sender, app) && args.ApplicationExitCode == 17, "committed code");
            app.Shutdown(33);
            args.ApplicationExitCode = -42;
        };
        app.Shutdown(17);
        app.Shutdown(99);
        Check(count == 1 && Code(app) == -42, "once and final code");
    });

    [Test] public void ShutdownUsesVirtualOverride() => OnOwner(() =>
    {
        var app = new OverrideProbe { Suppress = true };
        var count = 0;
        app.Exit += (_, _) => count++;
        app.Shutdown(71);
        Check(app.Calls == 1 && count == 0 && Code(app) == 71, "shutdown virtual suppression");
    });

    [Test] public void RunReturnsMutatedCodeAfterWindowClose() => OnOwner(() =>
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var factory = new HostFactory { PumpAction = () => app.Shutdown(12) };
        PresentationRuntime.HostFactory = factory;
        var window = new Window();
        var closed = 0;
        window.Closed += (_, _) => { closed++; app.Shutdown(444); };
        app.Exit += (_, e) =>
        {
            Check(closed == 1 && app.Windows.Count == 0 && factory.Disposals == 1, "windows close before Exit");
            Check(!app.Dispatcher.HasShutdownStarted && !app.Dispatcher.HasShutdownFinished, "live dispatcher during Exit");
            Check(ReferenceEquals(app.MainWindow, window) && ReferenceEquals(Application.Current, app), "retained singleton/main window");
            e.ApplicationExitCode = 85;
        };
        Check(app.Run(window) == 85, "Run final code");
        Check(app.Dispatcher.HasShutdownFinished, "Run dispatcher cleanup");
    });

    [Test] public void SessionRetainsThrowingHandlerCodeAndCleansUp() => OnOwner(() =>
    {
        var factory = new HostFactory();
        PresentationRuntime.HostFactory = factory;
        var app = new Application { MainWindow = new Window(), ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var session = PresentationRuntime.StartExternalApplication(app);
        _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
        var first = new Exception("exit subscriber");
        var laterCalls = 0;
        app.Exit += (_, e) => { e.ApplicationExitCode = -11; throw first; };
        app.Exit += (_, _) => laterCalls++;
        Check(ReferenceEquals(Capture(() => session.Shutdown(5)), first), "exit failure preserved");
        Check(session.ExitCode == -11 && laterCalls == 0 && factory.Disposals == 1 && app.Windows.Count == 0, "throw retains code and closes windows");
        Check(session.Dispatcher.HasShutdownFinished && !session.Pump(), "session dispatcher cleanup");
        app.Shutdown(90);
        Check(session.ExitCode == -11, "repeat retains failing exit code");
    });

    [Test] public void WindowFailurePrecedesExitAndBrowserFailures() => OnOwner(() =>
    {
        PresentationRuntime.HostFactory = new HostFactory();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(app);
        var first = new Exception("first window");
        var second = new Exception("second window");
        var window = new Window();
        var other = new Window();
        window.Show(); other.Show();
        window.Closed += (_, _) => throw first;
        other.Closed += (_, _) => throw second;
        using var browser = new WebBrowser();
        var backend = new Backend { DisposeFailure = new Exception("browser cleanup") };
        browser.AttachBackend(backend);
        app.Exit += (_, e) =>
        {
            Check(app.Windows.Count == 0 && backend.Disposals == 0, "all closes precede Exit; browser shutdown follows");
            e.ApplicationExitCode = 63;
            throw new Exception("exit later failure");
        };
        Check(ReferenceEquals(Capture(() => app.Shutdown(8)), first), "earliest window failure");
        Check(Code(app) == 63 && backend.Disposals == 1, "code and registry cleanup after failures");
    });

    [Test] public void ExitFailurePrecedesBrowserFailure() => OnOwner(() =>
    {
        var app = new Application();
        using var browser = new WebBrowser();
        var backend = new Backend { DisposeFailure = new Exception("browser") };
        browser.AttachBackend(backend);
        var first = new Exception("exit");
        app.Exit += (_, e) => { e.ApplicationExitCode = 73; throw first; };
        Check(ReferenceEquals(Capture(() => app.Shutdown(9)), first), "Exit first failure");
        Check(Code(app) == 73 && backend.Disposals == 1, "browser cleanup despite Exit failure");
    });

    [Test] public void PresentingDialogRejectsShutdownWithoutExit() => OnOwner(() =>
    {
        var app = new Application();
        using var browser = new WebBrowser();
        var backend = new Backend();
        browser.AttachBackend(backend);
        var count = 0;
        app.Exit += (_, _) => count++;
        browser.SetBrowserDialogHandler(_ => { app.Shutdown(29); return new(true); });
        Check(Capture(() => backend.DialogHandler!(new(BrowserDialogKind.Confirm, "test", string.Empty))) is InvalidOperationException, "dialog preflight rejection");
        Check(count == 0 && backend.Disposals == 0 && Code(app) == 0, "rejection is uncommitted");
        app.Shutdown(30);
        Check(count == 1 && Code(app) == 30 && backend.Disposals == 1, "shutdown after dialog");
    });

    private static int Code(Application app) => (int)typeof(Application).GetProperty("ExitCode", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(app)!;

    // Isolate independent application domains without replacing any lifecycle implementation.
    private static void OnOwner(Action action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = current.GetValue(null);
        var previousFactory = PresentationRuntime.HostFactory;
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
        PresentationRuntime.HostFactory = previousFactory;
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class HostFactory : IPresentationHostFactory
    {
        public int Disposals;
        public Action? PumpAction;
        public IWindowHost Create(Window window) => new Host(this);
    }
    private sealed class Host(HostFactory factory) : IWindowHost
    {
        public bool IsOpen { get; private set; }
        public bool Topmost { get; set; }
        public void Show() => IsOpen = true;
        public void Pump() => factory.PumpAction?.Invoke();
        public void Invalidate() { }
        public void Dispose() { if (IsOpen) { IsOpen = false; factory.Disposals++; } }
    }
}
