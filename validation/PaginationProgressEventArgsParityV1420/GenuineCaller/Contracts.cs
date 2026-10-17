using System.Reflection;
using System.Windows.Documents;

public static class PaginationProgressEventArgsReferenceCaller
{
    public static void Verify()
    {
        Construction();
        Boundaries();
        IndependentState();
        Inheritance();
        DelegateIdentity();
        DelegateComposition();
        Reflection();
    }

    public static void Construction()
    {
        var args = new PaginationProgressEventArgs(start: 12, count: 5);
        Require(args is EventArgs, "EventArgs inheritance");
        Require(args.Start == 12 && args.Count == 5, "Named constructor argument order");
        Require(args.GetType().Assembly.GetName().Name == "PresentationCore", "Physical owner");
    }

    public static void Boundaries()
    {
        foreach (var start in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var count in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            var args = new PaginationProgressEventArgs(start, count);
            Require(args.Start == start && args.Count == count, "Verbatim signed boundaries without validation or arithmetic");
            Require(args.Start == start && args.Count == count, "Repeated getter stability");
        }
    }

    public static void IndependentState()
    {
        var first = new PaginationProgressEventArgs(7, -9);
        var second = new PaginationProgressEventArgs(-9, 7);
        Require(!ReferenceEquals(first, second), "Independent object identity");
        Require(first.Start == 7 && first.Count == -9 && second.Start == -9 && second.Count == 7, "Independent retained state");
    }

    public static void Inheritance()
    {
        var args = new Derived(int.MaxValue, int.MinValue);
        Require(args.Start == int.MaxValue && args.Count == int.MinValue, "Public unsealed constructor inheritance");
    }

    public static void DelegateIdentity()
    {
        var sender = new object();
        var args = new PaginationProgressEventArgs(2, 3);
        object? observedSender = null;
        PaginationProgressEventArgs? observedArgs = null;
        PaginationProgressEventHandler handler = (s, e) => { observedSender = s; observedArgs = e; };
        handler(sender, args);
        Require(ReferenceEquals(sender, observedSender) && ReferenceEquals(args, observedArgs), "Sender and argument reference identity");
        handler(null!, null!);
        Require(observedSender is null && observedArgs is null, "Delegate imposes no null validation");
    }

    public static void DelegateComposition()
    {
        var calls = new List<int>();
        PaginationProgressEventHandler first = (_, _) => calls.Add(1);
        PaginationProgressEventHandler second = (_, _) => calls.Add(2);
        var combined = first + second;
        combined(new object(), new PaginationProgressEventArgs(0, 0));
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast order");
        calls.Clear();
        combined -= first;
        combined!(new object(), new PaginationProgressEventArgs(1, 1));
        Require(calls.SequenceEqual(new[] { 2 }), "Delegate removal");
    }

    public static void Reflection()
    {
        var type = typeof(PaginationProgressEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Class shape");
        var ctor = type.GetConstructors().Single();
        Require(ctor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "start", "count" }), "Constructor parameter names");
        Require(ctor.GetParameters().All(p => p.ParameterType == typeof(int)), "Constructor parameter types");
        foreach (var name in new[] { "Start", "Count" })
        {
            var property = type.GetProperty(name)!;
            Require(property.PropertyType == typeof(int) && property.GetMethod!.IsPublic && property.SetMethod is null, "Read-only public integer getter");
        }
        var fields = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Require(fields.Length == 2 && fields.All(f => f.IsInitOnly && f.FieldType == typeof(int)), "Readonly stored state");
        var handler = typeof(PaginationProgressEventHandler);
        Require(handler.IsPublic && handler.IsSealed && handler.BaseType == typeof(MulticastDelegate), "Delegate shape");
        Require(handler.Assembly == type.Assembly, "Same physical owner");
        var invoke = handler.GetMethod("Invoke")!;
        Require(invoke.ReturnType == typeof(void), "Void return");
        Require(invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "Delegate parameter names");
        Require(invoke.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(object), type }), "Delegate parameter types");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Derived(int start, int count) : PaginationProgressEventArgs(start, count);
}
