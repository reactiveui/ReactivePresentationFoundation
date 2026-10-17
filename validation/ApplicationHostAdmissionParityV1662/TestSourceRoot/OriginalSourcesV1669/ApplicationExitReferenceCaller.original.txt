using System.Reflection;
using System.Windows;

public static class ApplicationExitReferenceCaller
{
    public static void Verify()
    {
        Subscriptions();
        Overrides();
        Affinity();
    }

    public static void Subscriptions()
    {
        var app = new Probe();
        var args = Args(17);
        var calls = new List<int>();
        ExitEventHandler first = (sender, e) => { Check(ReferenceEquals(sender, app) && ReferenceEquals(e, args), "identity"); calls.Add(1); e.ApplicationExitCode++; };
        ExitEventHandler second = (_, e) => { calls.Add(2); Check(e.ApplicationExitCode == 18, "shared args"); };
        app.Raise(null!); // No subscribers: canonical OnExit accepts null.
        app.Exit += first;
        app.Exit += second;
        app.Raise(args);
        Check(calls.SequenceEqual(new[] { 1, 2 }), "multicast order");
        app.Exit -= first;
        app.Exit -= second;
        calls.Clear();
        app.Raise(args);
        Check(calls.Count == 0, "unsubscribe");
        var nullCalls = 0;
        ExitEventHandler nullHandler = (sender, e) => { Check(ReferenceEquals(sender, app) && e is null, "null delivery"); nullCalls++; };
        app.Exit += nullHandler;
        app.Raise(null!);
        Check(nullCalls == 1, "null callback");
        app.Exit -= nullHandler;
        var failure = new Exception("subscriber");
        app.Exit += (_, _) => throw failure;
        app.Exit += (_, _) => calls.Add(3);
        Check(ReferenceEquals(Capture(() => app.Raise(args)), failure) && calls.Count == 0, "unchanged subscriber exception");
    }

    public static void Overrides()
    {
        var app = new OverrideProbe();
        var calls = 0;
        app.Exit += (_, _) => calls++;
        app.Raise(Args(2));
        Check(app.Calls == 1 && calls == 1, "override base");
        app.Suppress = true;
        app.Raise(null!);
        Check(app.Calls == 2 && calls == 1, "override suppress");
    }

    public static void Affinity()
    {
        var app = new Probe();
        var calls = 0;
        ExitEventHandler handler = (_, _) => calls++;
        app.Exit += handler;
        Exception? add = null, remove = null, raise = null, shutdown = null;
        var thread = new Thread(() =>
        {
            add = Capture(() => app.Exit += handler);
            remove = Capture(() => app.Exit -= handler);
            raise = Capture(() => app.Raise(null!));
            shutdown = Capture(() => app.Shutdown());
        });
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)), "foreign deadline");
        Check(add is InvalidOperationException && remove is InvalidOperationException && raise is InvalidOperationException && shutdown is InvalidOperationException, "affinity");
        app.Raise(Args(0));
        Check(calls == 1, "foreign rejection preserves subscription");
        app.Exit -= handler;
    }

    public static ExitEventArgs Args(int code) => (ExitEventArgs)typeof(ExitEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(int) }, null)!.Invoke(new object[] { code });
    public static void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); }
    public static Exception? Capture(Action action) { try { action(); return null; } catch (Exception e) { return e; } }
    public class Probe : Application { public void Raise(ExitEventArgs args) => OnExit(args); }
    public sealed class OverrideProbe : Probe
    {
        public bool Suppress;
        public int Calls;
        protected override void OnExit(ExitEventArgs e) { Calls++; if (!Suppress) base.OnExit(e); }
    }
}
