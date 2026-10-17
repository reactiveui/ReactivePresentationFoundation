using System.Collections.Specialized;
using System.Reflection;
using System.Windows.Controls.Primitives;

public static class ItemsChangedEventArgsReferenceCaller
{
    public static void Verify()
    {
        Metadata();
        Payloads();
        Copies();
        DelegateIdentity();
        DelegateMulticast();
    }

    public static void Metadata()
    {
        var type = typeof(ItemsChangedEventArgs);
        Require(type.BaseType == typeof(EventArgs) && type.IsPublic && !type.IsSealed, "Public nonsealed EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical owner");
        Require(type.GetConstructors().Length == 0, "No public construction");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        Require(constructors.Length == 2 && constructors.All(c => c.IsAssembly), "Two internal constructors");
        foreach (var ctor in constructors)
        {
            var expected = ctor.GetParameters().Length == 5
                ? new[] { "action", "position", "oldPosition", "itemCount", "itemUICount" }
                : new[] { "action", "position", "itemCount", "itemUICount" };
            Require(ctor.GetParameters().Select(p => p.Name).SequenceEqual(expected), "Constructor parameter names");
        }
        foreach (var name in new[] { "Action", "Position", "OldPosition", "ItemCount", "ItemUICount" })
        {
            var property = type.GetProperty(name)!;
            Require(property.GetMethod!.IsPublic && property.SetMethod is null, "Read-only property " + name);
        }
        var handler = typeof(ItemsChangedEventHandler);
        Require(handler.IsSealed && handler.BaseType == typeof(MulticastDelegate) && handler.Assembly == type.Assembly, "Delegate metadata");
        var invoke = handler.GetMethod("Invoke")!;
        Require(invoke.ReturnType == typeof(void), "Void delegate");
        Require(invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "Delegate parameter names");
        Require(invoke.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(object), type }), "Delegate parameter types");
    }

    public static void Payloads()
    {
        foreach (var action in Enum.GetValues<NotifyCollectionChangedAction>().Concat(new[] { (NotifyCollectionChangedAction)(-1), (NotifyCollectionChangedAction)int.MaxValue }))
        foreach (var count in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var uiCount in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var full in new[] { false, true })
        {
            var position = new GeneratorPosition(int.MinValue, int.MaxValue);
            var old = new GeneratorPosition(int.MaxValue, int.MinValue);
            var args = Create(action, position, old, count, uiCount, full);
            Require(args.Action == action && args.ItemCount == count && args.ItemUICount == uiCount, "Unvalidated action and counts retained");
            Require(args.Position.Index == position.Index && args.Position.Offset == position.Offset, "Position retained");
            Require(args.OldPosition.Index == (full ? old.Index : -1) && args.OldPosition.Offset == (full ? old.Offset : 0), "Explicit or sentinel old position");
        }
    }

    public static void Copies()
    {
        var position = new GeneratorPosition(3, 7);
        var old = new GeneratorPosition(11, 13);
        var args = Create(NotifyCollectionChangedAction.Move, position, old, 17, 19, true);
        position.Index = 23;
        old.Offset = 29;
        var returned = args.Position;
        returned.Offset = 31;
        var returnedOld = args.OldPosition;
        returnedOld.Index = 37;
        Require(args.Position.Index == 3 && args.Position.Offset == 7 && args.OldPosition.Index == 11 && args.OldPosition.Offset == 13, "Constructor and getter struct copies");
        var second = Create(NotifyCollectionChangedAction.Reset, default, default, 0, 0, false);
        Require(!ReferenceEquals(args, second) && args.ItemCount == 17 && second.ItemCount == 0, "Independent event instances");
    }

    public static void DelegateIdentity()
    {
        var sender = new object();
        var args = Create(NotifyCollectionChangedAction.Add, default, default, 1, 1, false);
        object? actualSender = null;
        ItemsChangedEventArgs? actualArgs = null;
        ItemsChangedEventHandler handler = (s, e) => { actualSender = s; actualArgs = e; };
        handler(sender, args);
        Require(ReferenceEquals(sender, actualSender) && ReferenceEquals(args, actualArgs), "Sender and args identity");
        handler(null!, null!);
        Require(actualSender is null && actualArgs is null, "Null delegate arguments passed through");
    }

    public static void DelegateMulticast()
    {
        var calls = new List<int>();
        ItemsChangedEventHandler first = (_, _) => calls.Add(1);
        ItemsChangedEventHandler second = (_, _) => calls.Add(2);
        var combined = first + second;
        combined(null!, null!);
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast order");
        calls.Clear();
        combined -= first;
        combined!(null!, null!);
        Require(calls.SequenceEqual(new[] { 2 }), "Removal");
        calls.Clear();
        var failure = new InvalidOperationException("handler");
        ItemsChangedEventHandler throwing = (_, _) => throw failure;
        try { (throwing + second)(null!, null!); throw new Exception("Expected handler exception"); }
        catch (InvalidOperationException caught) { Require(ReferenceEquals(caught, failure), "Exact exception propagation"); }
        Require(calls.Count == 0, "Exception stops later subscriber");
    }

    private static ItemsChangedEventArgs Create(NotifyCollectionChangedAction action, GeneratorPosition position, GeneratorPosition old, int count, int uiCount, bool full)
    {
        var types = full
            ? new[] { typeof(NotifyCollectionChangedAction), typeof(GeneratorPosition), typeof(GeneratorPosition), typeof(int), typeof(int) }
            : new[] { typeof(NotifyCollectionChangedAction), typeof(GeneratorPosition), typeof(int), typeof(int) };
        object[] values = full ? new object[] { action, position, old, count, uiCount } : new object[] { action, position, count, uiCount };
        var ctor = typeof(ItemsChangedEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, types, null)!;
        return (ItemsChangedEventArgs)ctor.Invoke(values);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
