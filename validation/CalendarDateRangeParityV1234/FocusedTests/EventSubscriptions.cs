using System.ComponentModel;
using System.Windows.Controls;

public sealed class EventSubscriptions
{
    [Test]
    public void NullDuplicatesAndMissingHandlers()
    {
        var day = new DateTime(2026, 10, 17);
        var range = new CalendarDateRange(day);
        var calls = 0;
        PropertyChangedEventHandler handler = (_, _) => calls++;
        range.PropertyChanged += null;
        range.PropertyChanged -= null;
        range.PropertyChanged -= handler;
        range.PropertyChanged += handler;
        range.PropertyChanged += handler;
        range.End = day.AddDays(1);
        CalendarDateRangeReferenceCaller.Check(calls == 2, "duplicate subscriptions are retained");
        range.PropertyChanged -= handler;
        range.End = day.AddDays(2);
        CalendarDateRangeReferenceCaller.Check(calls == 3, "removal removes one occurrence");
        range.PropertyChanged -= handler;
        range.PropertyChanged -= handler;
        range.End = day.AddDays(3);
        CalendarDateRangeReferenceCaller.Check(calls == 3, "empty and missing removals are harmless");
    }

    [Test]
    public void NotificationUsesSubscriptionSnapshot()
    {
        var day = new DateTime(2026, 10, 17);
        var range = new CalendarDateRange(day);
        var calls = new List<string>();
        PropertyChangedEventHandler later = (_, _) => calls.Add("later");
        PropertyChangedEventHandler added = (_, _) => calls.Add("added");
        PropertyChangedEventHandler first = (_, _) =>
        {
            calls.Add("first");
            range.PropertyChanged -= later;
            range.PropertyChanged += added;
        };
        range.PropertyChanged += first;
        range.PropertyChanged += later;
        range.End = day.AddDays(1);
        CalendarDateRangeReferenceCaller.Check(calls.SequenceEqual(new[] { "first", "later" }), "in-flight notification retains its snapshot");
        calls.Clear();
        range.End = day.AddDays(2);
        CalendarDateRangeReferenceCaller.Check(calls.SequenceEqual(new[] { "first", "added" }), "next notification observes subscription changes");
    }

    [Test]
    public void ConcurrentSubscriptionsDoNotLoseUpdates()
    {
        var day = new DateTime(2026, 10, 17);
        var range = new CalendarDateRange(day);
        var calls = new int[256];
        var handlers = Enumerable.Range(0, calls.Length)
            .Select(index => new PropertyChangedEventHandler((_, _) => calls[index]++))
            .ToArray();
        Parallel.For(0, handlers.Length, index => range.PropertyChanged += handlers[index]);
        range.End = day.AddDays(1);
        CalendarDateRangeReferenceCaller.Check(calls.All(count => count == 1), "all concurrent additions survive");
        Parallel.For(0, handlers.Length, index => range.PropertyChanged -= handlers[index]);
        range.End = day.AddDays(2);
        CalendarDateRangeReferenceCaller.Check(calls.All(count => count == 1), "all concurrent removals survive");
    }
}
