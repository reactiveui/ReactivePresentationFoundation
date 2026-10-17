using System.Windows;
using RPF.Presentation;

public sealed class FactoryTests
{
    [Test]
    public void FactoryPreservesScalesAndEventWithNullSource()
    {
        var oldDpi = new DpiScale(1.25, 1.5);
        var newDpi = new DpiScale(2, 2.5);
        var routedEvent = EventManager.RegisterRoutedEvent("DpiFactoryV1502", RoutingStrategy.Direct, typeof(DpiChangedEventHandler), typeof(FactoryTests));
        var args = DpiEventFactory.Create(oldDpi, newDpi, routedEvent);
        Require(args.OldDpi.DpiScaleX == 1.25 && args.OldDpi.DpiScaleY == 1.5, "Old scale retained");
        Require(args.NewDpi.DpiScaleX == 2 && args.NewDpi.DpiScaleY == 2.5, "New scale retained");
        Require(ReferenceEquals(args.RoutedEvent, routedEvent), "Routed event retained");
        Require(args.Source is null && args.OriginalSource is null && !args.Handled, "Default event state retained");
        var empty = DpiEventFactory.Create(default, default, null!);
        Require(empty.RoutedEvent is null && empty.Source is null && empty.OriginalSource is null, "Null event retained");
        Require(empty.OldDpi.DpiScaleX == 0 && empty.NewDpi.DpiScaleY == 0, "Default scale retained");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
