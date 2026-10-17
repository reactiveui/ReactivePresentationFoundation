#nullable disable
using System;
using System.Windows;
using System.Windows.Controls.Primitives;

public static class DragTypedDispatchReferenceCaller
{
    public static void Verify() { Construction(); Dispatch(); Failures(); Routing(); }
    public static void Construction()
    {
        var s = new Started(double.NaN, double.NegativeInfinity);
        Check(double.IsNaN(s.HorizontalOffset) && double.IsNegativeInfinity(s.VerticalOffset) && s.RoutedEvent == Thumb.DragStartedEvent);
        var d = new Delta(-0.0, double.PositiveInfinity);
        Check(BitConverter.DoubleToInt64Bits(d.HorizontalChange) == long.MinValue && double.IsPositiveInfinity(d.VerticalChange) && d.RoutedEvent == Thumb.DragDeltaEvent);
        var c = new Completed(-3, 4, true);
        Check(c.HorizontalChange == -3 && c.VerticalChange == 4 && c.Canceled && c.RoutedEvent == Thumb.DragCompletedEvent);
        Check(!new Completed(0, 0, false).Canceled);
    }
    public static void Dispatch()
    {
        var sender = new object();
        var s = new Started(1, 2); var d = new Delta(3, 4); var c = new Completed(5, 6, false);
        foreach (var target in new[] { sender, null })
        {
            int calls = 0;
            s.Dispatch(new DragStartedEventHandler((o, e) => { Check(ReferenceEquals(o, target) && ReferenceEquals(e, s)); calls++; }), target);
            d.Dispatch(new DragDeltaEventHandler((o, e) => { Check(ReferenceEquals(o, target) && ReferenceEquals(e, d)); calls++; }), target);
            c.Dispatch(new DragCompletedEventHandler((o, e) => { Check(ReferenceEquals(o, target) && ReferenceEquals(e, c)); calls++; }), target);
            Check(calls == 3);
        }
        var failure = new Marker();
        ThrowsSame(() => s.Dispatch(new DragStartedEventHandler((_, _) => throw failure), sender), failure);
        ThrowsSame(() => d.Dispatch(new DragDeltaEventHandler((_, _) => throw failure), sender), failure);
        ThrowsSame(() => c.Dispatch(new DragCompletedEventHandler((_, _) => throw failure), sender), failure);
        int sequence = 0;
        DragStartedEventHandler sh = (_, _) => Check(++sequence == 1); sh += (_, _) => Check(++sequence == 2); s.Dispatch(sh, sender); Check(sequence == 2);
        sequence = 0;
        DragDeltaEventHandler dh = (_, _) => Check(++sequence == 1); dh += (_, _) => Check(++sequence == 2); d.Dispatch(dh, sender); Check(sequence == 2);
        sequence = 0;
        DragCompletedEventHandler ch = (_, _) => Check(++sequence == 1); ch += (_, _) => Check(++sequence == 2); c.Dispatch(ch, sender); Check(sequence == 2);
    }
    public static void Failures()
    {
        foreach (Action<Delegate, object> dispatch in new Action<Delegate, object>[] { new Started(0,0).Dispatch, new Delta(0,0).Dispatch, new Completed(0,0,false).Dispatch })
        {
            Throws<NullReferenceException>(() => dispatch(null, null));
            Throws<InvalidCastException>(() => dispatch(new Action<object, RoutedEventArgs>((_, _) => throw new Exception("must not run")), null));
            Throws<InvalidCastException>(() => dispatch(new RoutedEventHandler((_, _) => throw new Exception("must not run")), new object()));
        }
        // Null event arguments are a delegate contract, not a fabricated instance dispatch.
        new DragStartedEventHandler((_, e) => Check(e == null))(null, null);
        new DragDeltaEventHandler((_, e) => Check(e == null))(null, null);
        new DragCompletedEventHandler((_, e) => Check(e == null))(null, null);
    }
    public static void Routing()
    {
        var thumb = new Thumb(); var s = new Started(1,2); var d = new Delta(3,4); var c = new Completed(5,6,true); int calls = 0;
        thumb.DragStarted += (sender, e) => { Check(ReferenceEquals(sender, thumb) && ReferenceEquals(e, s)); calls++; };
        thumb.DragDelta += (sender, e) => { Check(ReferenceEquals(sender, thumb) && ReferenceEquals(e, d)); calls++; };
        thumb.DragCompleted += (sender, e) => { Check(ReferenceEquals(sender, thumb) && ReferenceEquals(e, c)); calls++; };
        thumb.RaiseEvent(s); thumb.RaiseEvent(d); thumb.RaiseEvent(c); Check(calls == 3);
        var failure = new Marker(); var other = new Thumb();
        other.DragStarted += (_, _) => throw failure;
        other.DragDelta += (_, _) => throw failure;
        other.DragCompleted += (_, _) => throw failure;
        ThrowsSame(() => other.RaiseEvent(new Started(0,0)), failure);
        ThrowsSame(() => other.RaiseEvent(new Delta(0,0)), failure);
        ThrowsSame(() => other.RaiseEvent(new Completed(0,0,false)), failure);
    }
    private static void Check(bool condition) { if (!condition) throw new Exception("Contract mismatch"); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new Exception("Missing " + typeof(T).Name); }
    private static void ThrowsSame(Action action, Exception expected) { try { action(); } catch (Exception actual) { Check(ReferenceEquals(actual, expected)); return; } throw new Exception("Missing original exception"); }
    private sealed class Marker : Exception { }
    public class Started(double x, double y) : DragStartedEventArgs(x, y) { public void Dispatch(Delegate genericHandler, object genericTarget) => base.InvokeEventHandler(genericHandler, genericTarget); }
    public class Delta(double x, double y) : DragDeltaEventArgs(x, y) { public void Dispatch(Delegate genericHandler, object genericTarget) => base.InvokeEventHandler(genericHandler, genericTarget); }
    public class Completed(double x, double y, bool canceled) : DragCompletedEventArgs(x, y, canceled) { public void Dispatch(Delegate genericHandler, object genericTarget) => base.InvokeEventHandler(genericHandler, genericTarget); }
}
