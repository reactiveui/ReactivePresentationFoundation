using System.Windows;

// Compiled against official references; only public/protected calls target candidate at runtime.
public static class ApplicationStartupReferenceCaller
{
    public static void Verify()
    {
        var app = new Probe();
        var calls = 0;
        StartupEventHandler handler = (sender, args) =>
        {
            Check(ReferenceEquals(sender, app) && args is null, "null identity");
            calls++;
        };
        app.Raise(null!);
        app.Startup += null!;
        app.Startup -= null!;
        app.Startup += handler;
        app.Startup += handler;
        app.Raise(null!);
        Check(calls == 2, "duplicate multicast");
        app.Startup -= handler;
        app.Raise(null!);
        Check(calls == 3, "remove last matching delegate");
        Exception? add = null, remove = null, raise = null;
        var thread = new Thread(() =>
        {
            add = Capture(() => app.Startup += handler);
            remove = Capture(() => app.Startup -= handler);
            raise = Capture(() => app.Raise(null!));
        });
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)), "foreign deadline");
        Check(add is InvalidOperationException && remove is InvalidOperationException && raise is InvalidOperationException, "owner checks");
        app.Raise(null!);
        Check(calls == 4, "rejection preserved subscribers");
        app.Startup -= handler;
        var first = new Exception("subscriber");
        app.Startup += (_, _) => throw first;
        app.Startup += (_, _) => calls++;
        Check(ReferenceEquals(Capture(() => app.Raise(null!)), first) && calls == 4, "unchanged throw stops multicast");
        app.Suppress = true;
        app.Raise(null!);
        app.Dispatcher.InvokeShutdown();
    }
    private static void Check(bool value, string contract) { if (!value) throw new InvalidOperationException(contract); }
    private static Exception? Capture(Action action) { try { action(); return null; } catch (Exception e) { return e; } }
    private sealed class Probe : Application
    {
        public bool Suppress { get; set; }
        public void Raise(StartupEventArgs args) => OnStartup(args);
        protected override void OnStartup(StartupEventArgs e) { if (!Suppress) base.OnStartup(e); }
    }
}
