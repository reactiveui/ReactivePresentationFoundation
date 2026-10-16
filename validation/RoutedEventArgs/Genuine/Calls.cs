using System.Windows;

namespace RoutedEventArgsContract.Genuine;

public static class Calls
{
    public static int Run()
    {
        var eventId = EventManager.RegisterRoutedEvent("ArgsContract", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Calls));
        var empty = new System.Windows.RoutedEventArgs();
        Require(empty.RoutedEvent is null && empty.Source is null && empty.OriginalSource is null && !empty.Handled);
        var eventOnly = new System.Windows.RoutedEventArgs(eventId);
        Require(ReferenceEquals(eventOnly.RoutedEvent, eventId) && eventOnly.Source is null && eventOnly.OriginalSource is null);
        var first = new object(); var second = new object();
        var seeded = new ProbeArgs(eventId, first);
        Require(ReferenceEquals(seeded.Source, first) && ReferenceEquals(seeded.OriginalSource, first) && seeded.Sources.Count == 0);
        seeded.Source = first;
        seeded.Source = second;
        seeded.Source = null;
        seeded.Source = first;
        Require(seeded.Sources.Count == 3 && ReferenceEquals(seeded.OriginalSource, first));
        seeded.RoutedEvent = null; seeded.Handled = true; seeded.Handled = false; seeded.RoutedEvent = eventId;
        var node = new UIElement();
        var count = 0;
        RoutedEventHandler handler = (sender, e) =>
        {
            Require(ReferenceEquals(sender, node) && ReferenceEquals(e.Source, node) && ReferenceEquals(e.OriginalSource, node));
            e.Source = second; e.Handled = true; count++;
            Throws<InvalidOperationException>(() => e.RoutedEvent = null);
        };
        node.AddHandler(eventId, handler);
        var args = new ProbeArgs(eventId, null);
        node.RaiseEvent(args);
        CheckCount(count, 1); Require(args.Handlers.Count == 1 && ReferenceEquals(args.Handlers[0], handler));
        Require(ReferenceEquals(args.OriginalSource, node) && ReferenceEquals(args.Source, second));
        args.RoutedEvent = null; args.RoutedEvent = eventId;
        node.RemoveHandler(eventId, handler);
        var failure = new InvalidDataException("handler failure");
        RoutedEventHandler throwing = (_, _) => throw failure;
        node.AddHandler(eventId, throwing);
        args.Handled = false;
        try { node.RaiseEvent(args); throw new InvalidOperationException("Expected handler failure."); }
        catch (InvalidDataException caught) { Require(ReferenceEquals(caught, failure)); }
        args.RoutedEvent = null;
        return count;
    }

    private static void CheckCount(int actual, int expected) => Require(actual == expected);
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Genuine reference-compiled caller contract failed."); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
}

public class ProbeArgs : System.Windows.RoutedEventArgs
{
    public ProbeArgs(RoutedEvent? routedEvent, object? source) : base(routedEvent, source) { }
    public List<object?> Sources { get; } = [];
    public List<Delegate> Handlers { get; } = [];
    public Action<object?>? SourceChanged { get; set; }
    public Action<Delegate, object?>? Dispatching { get; set; }
    public Delegate? ReplacementHandler { get; set; }
    public void Invoke(Delegate handler, object? sender) => base.InvokeEventHandler(handler, sender);
    protected override void OnSetSource(object? source)
    {
        base.OnSetSource(source);
        Sources.Add(source);
        SourceChanged?.Invoke(source);
    }
    protected override void InvokeEventHandler(Delegate genericHandler, object? genericTarget)
    {
        Handlers.Add(genericHandler);
        Dispatching?.Invoke(genericHandler, genericTarget);
        base.InvokeEventHandler(ReplacementHandler ?? genericHandler, genericTarget);
    }
}
