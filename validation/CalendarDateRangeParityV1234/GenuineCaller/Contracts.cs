using System.ComponentModel;
using System.Windows.Controls;

public static class CalendarDateRangeReferenceCaller
{
    public static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Verify()
    {
        Constructors();
        Changes();
        FailuresAndSubscriptions();
    }

    public static void Constructors()
    {
        var full = new CalendarDateRange();
        Check(full.Start == DateTime.MinValue && full.End == DateTime.MaxValue, "default bounds");
        var day = new DateTime(2026, 10, 17, 13, 41, 12, DateTimeKind.Utc).AddTicks(43);
        var single = new CalendarDateRange(day);
        Check(single.Start == day && single.End == day && single.Start.Kind == DateTimeKind.Utc, "single retains ticks and kind");
        var reversed = new CalendarDateRange(day, day.AddDays(-3));
        Check(reversed.End == day, "reversed bounds coerce");
        reversed.Start = day.AddDays(-5);
        Check(reversed.End == day.AddDays(-3), "raw end restored");
        single.End = day.AddDays(1);
        single.Start = day.AddHours(1);
        Check(single.End == day.AddDays(1), "unsubscribed changes");
    }

    public static void Changes()
    {
        var day = new DateTime(2026, 10, 17);
        var range = new CalendarDateRange(day, day.AddDays(2));
        var names = new List<string?>();
        INotifyPropertyChanged observable = range;
        PropertyChangedEventHandler handler = (sender, e) =>
        {
            Check(ReferenceEquals(sender, range), "event sender");
            names.Add(e.PropertyName);
        };
        observable.PropertyChanged += handler;
        range.Start = day;
        range.End = day.AddDays(2);
        Check(names.Count == 0, "unchanged values silent");
        range.Start = day.AddDays(1);
        Check(names.SequenceEqual(new[] { "Start" }), "start alone");
        names.Clear();
        range.Start = day.AddDays(4);
        Check(names.SequenceEqual(new[] { "Start", "End" }), "start then end");
        names.Clear();
        range.End = day.AddDays(-10);
        Check(names.Count == 0, "equal coerced end ignored");
        range.Start = day;
        Check(range.End == day.AddDays(2), "ignored end setter preserves raw end");
        names.Clear();
        range.End = day.AddDays(3);
        Check(names.SequenceEqual(new[] { "End" }), "end change");
        observable.PropertyChanged -= handler;
        range.End = day.AddDays(-2);
        Check(range.End == day, "end setter stores reversed raw value");
        range.Start = day.AddDays(-4);
        Check(range.End == day.AddDays(-2), "raw setter end restored");
    }

    public static void FailuresAndSubscriptions()
    {
        var range = new CalendarDateRange(DateTime.MinValue);
        PropertyChangedEventHandler handler = (_, _) => throw new ApplicationException("notification");
        range.PropertyChanged += handler;
        try { range.End = DateTime.MaxValue; throw new InvalidOperationException("expected callback exception"); }
        catch (ApplicationException) { Check(range.End == DateTime.MaxValue, "end mutates before notification"); }
        try { range.Start = DateTime.MaxValue; throw new InvalidOperationException("expected callback exception"); }
        catch (ApplicationException) { Check(range.Start == DateTime.MaxValue, "start mutates before notification"); }
        range.PropertyChanged -= handler;
    }
}
