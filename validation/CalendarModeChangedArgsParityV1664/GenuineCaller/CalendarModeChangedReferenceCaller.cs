using System;
using System.Windows;
using System.Windows.Controls;

public static class CalendarModeChangedReferenceCaller
{
    public static void Verify()
    {
        DefinedPairs();
        UndefinedValues();
        InheritedState();
        OpenClass();
    }

    public static void DefinedPairs()
    {
        var modes = new[] { CalendarMode.Month, CalendarMode.Year, CalendarMode.Decade };
        foreach (var oldMode in modes)
        foreach (var newMode in modes)
        {
            var value = new CalendarModeChangedEventArgs(oldMode, newMode);
            Payload(value, oldMode, newMode);
            Check(!value.Handled && value.Source is null && value.OriginalSource is null && value.RoutedEvent is null, "base defaults");
        }
    }

    public static void UndefinedValues()
    {
        var pairs = new[] { (int.MinValue, int.MaxValue), (-1, 0), (2, 3), (42, 42), (int.MaxValue, int.MinValue) };
        foreach (var pair in pairs)
            Payload(new CalendarModeChangedEventArgs((CalendarMode)pair.Item1, (CalendarMode)pair.Item2), (CalendarMode)pair.Item1, (CalendarMode)pair.Item2);
    }

    public static void InheritedState()
    {
        var value = new CalendarModeChangedEventArgs(CalendarMode.Decade, CalendarMode.Month);
        var first = new object();
        var second = new object();
        var identity = EventManager.RegisterRoutedEvent("CalendarModeChangedV1664", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(CalendarModeChangedReferenceCaller));
        value.RoutedEvent = identity;
        value.Source = first;
        value.Handled = true;
        Check(ReferenceEquals(value.RoutedEvent, identity) && ReferenceEquals(value.Source, first) && ReferenceEquals(value.OriginalSource, first) && value.Handled, "mutated base state");
        Payload(value, CalendarMode.Decade, CalendarMode.Month);
        value.Source = second;
        value.Handled = false;
        value.RoutedEvent = null!;
        Check(ReferenceEquals(value.Source, second) && ReferenceEquals(value.OriginalSource, first) && !value.Handled && value.RoutedEvent is null, "restored base state");
        Payload(value, CalendarMode.Decade, CalendarMode.Month);
    }

    public static void OpenClass()
    {
        var value = new Derived((CalendarMode)17, (CalendarMode)(-19));
        Payload(value, (CalendarMode)17, (CalendarMode)(-19));
        Check(value is RoutedEventArgs, "routed base identity");
    }

    private static void Payload(CalendarModeChangedEventArgs value, CalendarMode oldMode, CalendarMode newMode)
    {
        Check(value.OldMode == oldMode, "old payload");
        Check(value.NewMode == newMode, "new payload");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Derived : CalendarModeChangedEventArgs
    {
        internal Derived(CalendarMode oldMode, CalendarMode newMode) : base(oldMode, newMode) { }
    }
}
