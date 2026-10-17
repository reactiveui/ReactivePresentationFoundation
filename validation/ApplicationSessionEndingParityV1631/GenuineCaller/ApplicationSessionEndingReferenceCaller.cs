using System.Reflection;
using System.Windows;

public static class ApplicationSessionEndingReferenceCaller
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
        var args = Args(ReasonSessionEnding.Logoff);
        var calls = new List<int>();
        SessionEndingCancelEventHandler first = (sender, e) =>
        {
            Check(ReferenceEquals(sender, app) && ReferenceEquals(e, args), "sender/args identity");
            Check(e.ReasonSessionEnding == ReasonSessionEnding.Logoff, "reason identity");
            calls.Add(1); e.Cancel = true;
        };
        SessionEndingCancelEventHandler second = (_, e) => { calls.Add(2); Check(e.Cancel, "shared cancellation"); e.Cancel = false; };
        app.Raise(null!);
        app.SessionEnding += null!;
        app.SessionEnding -= null!;
        app.SessionEnding += first;
        app.SessionEnding += second;
        app.Raise(args);
        Check(calls.SequenceEqual(new[] { 1, 2 }) && !args.Cancel, "multicast order/cancellation");
        app.SessionEnding -= first;
        app.SessionEnding -= second;
        calls.Clear();
        app.Raise(args);
        Check(calls.Count == 0, "unsubscribe");
        var duplicates = 0;
        SessionEndingCancelEventHandler duplicate = (_, _) => duplicates++;
        app.SessionEnding += duplicate;
        app.SessionEnding += duplicate;
        app.Raise(args);
        Check(duplicates == 2, "duplicate subscription");
        app.SessionEnding -= duplicate;
        app.Raise(args);
        Check(duplicates == 3, "remove one occurrence");
        app.SessionEnding -= duplicate;
        app.SessionEnding -= duplicate;
        app.Raise(args);
        Check(duplicates == 3, "remove missing handler");
        var nullCalls = 0;
        SessionEndingCancelEventHandler nullHandler = (sender, e) => { Check(ReferenceEquals(sender, app) && e is null, "null delivery"); nullCalls++; };
        app.SessionEnding += nullHandler;
        app.Raise(null!);
        Check(nullCalls == 1, "null callback");
        app.SessionEnding -= nullHandler;
        var failure = new Exception("subscriber");
        app.SessionEnding += (_, _) => throw failure;
        app.SessionEnding += (_, _) => calls.Add(3);
        Check(ReferenceEquals(Capture(() => app.Raise(args)), failure) && calls.Count == 0, "unchanged subscriber exception");
    }

    public static void Overrides()
    {
        var app = new OverrideProbe();
        var calls = 0;
        app.SessionEnding += (_, _) => calls++;
        app.Raise(Args(ReasonSessionEnding.Shutdown));
        Check(app.Calls == 1 && calls == 1, "override base");
        app.Suppress = true;
        app.Raise(null!);
        Check(app.Calls == 2 && calls == 1, "override suppression");
    }

    public static void Affinity()
    {
        var app = new Probe();
        var calls = 0;
        SessionEndingCancelEventHandler handler = (_, _) => calls++;
        app.SessionEnding += handler;
        Exception? add = null, remove = null, raise = null, emptyRaise = null;
        var empty = new Probe();
        var thread = new Thread(() =>
        {
            add = Capture(() => app.SessionEnding += handler);
            remove = Capture(() => app.SessionEnding -= handler);
            raise = Capture(() => app.Raise(null!));
            emptyRaise = Capture(() => empty.Raise(null!));
        });
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)), "foreign deadline");
        Check(add is InvalidOperationException && remove is InvalidOperationException && raise is InvalidOperationException && emptyRaise is InvalidOperationException, "owner affinity");
        app.Raise(Args(ReasonSessionEnding.Shutdown));
        Check(calls == 1, "foreign rejection preserves subscription");
        app.SessionEnding -= handler;
    }

    public static SessionEndingCancelEventArgs Args(ReasonSessionEnding reason) => (SessionEndingCancelEventArgs)typeof(SessionEndingCancelEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(ReasonSessionEnding) }, null)!.Invoke(new object[] { reason });
    public static void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); }
    public static Exception? Capture(Action action) { try { action(); return null; } catch (Exception e) { return e; } }
    public class Probe : Application { public void Raise(SessionEndingCancelEventArgs args) => OnSessionEnding(args); }
    public sealed class OverrideProbe : Probe
    {
        public bool Suppress;
        public int Calls;
        protected override void OnSessionEnding(SessionEndingCancelEventArgs e) { Calls++; if (!Suppress) base.OnSessionEnding(e); }
    }
}
