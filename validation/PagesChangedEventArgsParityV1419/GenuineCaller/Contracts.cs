using System.Windows.Documents;

public static class PagesChangedEventArgsReferenceCaller
{
    public static void Verify()
    {
        Construction();
        IntegerBoundaries();
        IndependentState();
        Inheritance();
        DelegateIdentity();
        DelegateMulticast();
    }

    public static void Construction()
    {
        var args = new PagesChangedEventArgs(start: 3, count: 7);
        Require(args is EventArgs, "EventArgs inheritance");
        Require(args.Start == 3 && args.Count == 7, "Named constructor parameters and independent values");
        Require(args.GetType().Assembly.GetName().Name == "PresentationCore", "Physical PresentationCore owner");
        Require(typeof(PagesChangedEventHandler).Assembly == args.GetType().Assembly, "Delegate physical owner");
    }

    public static void IntegerBoundaries()
    {
        foreach (var start in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            foreach (var count in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
            {
                var args = new PagesChangedEventArgs(start, count);
                Require(args.Start == start && args.Count == count, "All integer values retained without validation, clamping or range arithmetic");
                Require(args.Start == start && args.Count == count, "Repeated reads preserve boundary values");
            }
        }
    }

    public static void IndependentState()
    {
        var first = new PagesChangedEventArgs(17, 23);
        var second = new PagesChangedEventArgs(29, 31);
        Require(!ReferenceEquals(first, second), "Separate event argument identity");
        Require(first.Start == 17 && first.Count == 23 && second.Start == 29 && second.Count == 31, "Independent immutable ranges");
    }

    public static void Inheritance()
    {
        var args = new Derived(int.MinValue, int.MaxValue);
        Require(args.Start == int.MinValue && args.Count == int.MaxValue, "Public nonsealed inheritance and base constructor");
    }

    public static void DelegateIdentity()
    {
        var sender = new object();
        var args = new Derived(5, 8);
        object? receivedSender = null;
        PagesChangedEventArgs? receivedArgs = null;
        PagesChangedEventHandler handler = (s, e) => { receivedSender = s; receivedArgs = e; };
        handler(sender, args);
        Require(ReferenceEquals(sender, receivedSender) && ReferenceEquals(args, receivedArgs), "Delegate preserves sender and derived args identity");
        handler(null!, null!);
        Require(receivedSender is null && receivedArgs is null, "Delegate accepts null references without wrapper validation");
    }

    public static void DelegateMulticast()
    {
        var calls = new List<int>();
        PagesChangedEventHandler first = (_, _) => calls.Add(1);
        PagesChangedEventHandler second = (_, _) => calls.Add(2);
        var combined = first + second;
        combined(new object(), new PagesChangedEventArgs(0, int.MaxValue));
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast invocation order");
        calls.Clear();
        combined -= first;
        combined!(null!, new PagesChangedEventArgs(-1, -1));
        Require(calls.SequenceEqual(new[] { 2 }), "Delegate removal retains remaining subscriber");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Derived(int start, int count) : PagesChangedEventArgs(start, count);
}
