using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

public static class TextArgsContractCalls
{
    private static int checks;

    public static int Observe()
    {
        checks = 0;
        Check(Enum.GetNames<UndoAction>().SequenceEqual(new[] { "None", "Merge", "Undo", "Redo", "Clear", "Create" }), "runtime enum names");
        Check(Enum.GetValues<UndoAction>().Select(value => (int)value).SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }), "runtime enum values");
        var routed = EventManager.RegisterRoutedEvent("TextArgsV2081", RoutingStrategy.Bubble, typeof(TextChangedEventHandler), typeof(TextArgsContractCalls));
        foreach (var action in new[] { UndoAction.None, UndoAction.Merge, UndoAction.Undo, UndoAction.Redo, UndoAction.Clear, UndoAction.Create })
        {
            var args = new TextChangedEventArgs(routed, action);
            Check(ReferenceEquals(args.RoutedEvent, routed) && args.UndoAction == action, "ctor2 identity/action");
            Check(args.Changes != null && args.Changes.Count == 0 && args.Changes.IsReadOnly, "ctor2 empty readonly changes");
            Check(args.Source == null && args.OriginalSource == null && !args.Handled, "base defaults");
            var list = new List<TextChange>();
            var supplied = new TextChangedEventArgs(routed, action, list);
            Check(ReferenceEquals(supplied.Changes, list), "ctor3 retains collection");
            // TextChange has no public constructor. This allocation exercises only getter defaults.
            var change = (TextChange)RuntimeHelpers.GetUninitializedObject(typeof(TextChange));
            Check(change.Offset == 0 && change.AddedLength == 0 && change.RemovedLength == 0, "TextChange zero getters");
            list.Add(change);
            Check(supplied.Changes.Count == 1 && ReferenceEquals(supplied.Changes.Single(), change), "collection mutations retained");
            Check(new TextChangedEventArgs(routed, action, null!).Changes == null, "supplied null collection retained");
        }
        foreach (var value in new[] { int.MinValue, -1, 6, int.MaxValue })
        {
            var exception = Throws<InvalidEnumArgumentException>(() => _ = new TextChangedEventArgs(routed, (UndoAction)value));
            Check(exception.ParamName == "action", "invalid enum ctor2 parameter");
            exception = Throws<InvalidEnumArgumentException>(() => _ = new TextChangedEventArgs(routed, (UndoAction)value, null!));
            Check(exception.ParamName == "action", "invalid enum ctor3 parameter");
        }
        Check(Throws<ArgumentNullException>(() => _ = new TextChangedEventArgs(null!, UndoAction.None)).ParamName == "id", "ctor2 null id");
        Check(Throws<ArgumentNullException>(() => _ = new TextChangedEventArgs(null!, UndoAction.None, null!)).ParamName == "id", "ctor3 null id");
        Check(Throws<ArgumentNullException>(() => _ = new TextChangedEventArgs(null!, (UndoAction)(-1), null!)).ParamName == "id", "null id wins invalid enum");
        Check(Throws<ArgumentNullException>(() => _ = new TextChangedEventArgs(null!, (UndoAction)(-1))).ParamName == "id", "ctor2 null id wins invalid enum");
        var probe = new DispatchProbe(routed, UndoAction.Create);
        object target = new();
        int calls = 0;
        TextChangedEventHandler handler = (sender, args) => {
            Check(ReferenceEquals(sender, target) && ReferenceEquals(args, probe), "typed handler sender and args");
            calls++;
        };
        probe.Dispatch(handler, target);
        Check(calls == 1, "typed handler invoked once");
        probe.Dispatch((TextChangedEventHandler)((sender, args) => Check(sender == null && ReferenceEquals(args, probe), "null target retained")), null!);
        Throws<InvalidCastException>(() => probe.Dispatch((EventHandler)((_, _) => { }), target));
        Throws<NullReferenceException>(() => probe.Dispatch(null!, target));
        Console.WriteLine("PASS TextArgsContractCalls checks=" + checks);
        return checks;
    }

    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
        checks++;
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T exception) { checks++; return exception; }
        throw new InvalidOperationException("Expected " + typeof(T).FullName);
    }

    private sealed class DispatchProbe(RoutedEvent routed, UndoAction action) : TextChangedEventArgs(routed, action)
    {
        public void Dispatch(Delegate handler, object target) => base.InvokeEventHandler(handler, target);
    }
}
