using System.Windows.Controls;

public static class AddingNewItemEventArgsReferenceCaller
{
    public static void Verify()
    {
        Construction();
        NullMutation();
        ReferenceMutation();
        ValueMutation();
        Inheritance();
    }

    public static void Construction()
    {
        var args = new AddingNewItemEventArgs();
        Require(args is EventArgs, "EventArgs inheritance");
        Require(args.NewItem is null, "Default NewItem must be null");
        Require(args.GetType().Assembly.GetName().Name == "PresentationFramework", "Physical PF owner");
    }

    public static void NullMutation()
    {
        var args = new AddingNewItemEventArgs { NewItem = new object() };
        args.NewItem = null;
        Require(args.NewItem is null, "Null reset");
        args.NewItem = null;
        Require(args.NewItem is null, "Repeated null reset");
    }

    public static void ReferenceMutation()
    {
        var first = new object();
        var second = new object();
        var args = new AddingNewItemEventArgs { NewItem = first };
        Require(ReferenceEquals(first, args.NewItem), "First reference identity");
        args.NewItem = second;
        Require(ReferenceEquals(second, args.NewItem), "Replacement reference identity");
        Require(new AddingNewItemEventArgs().NewItem is null, "Independent instance state");
    }

    public static void ValueMutation()
    {
        object boxed = 42;
        var args = new AddingNewItemEventArgs { NewItem = boxed };
        Require(ReferenceEquals(boxed, args.NewItem), "Box identity");
        Require((int)args.NewItem == 42, "Boxed integer value");
        args.NewItem = DateTime.UnixEpoch;
        Require((DateTime)args.NewItem == DateTime.UnixEpoch, "Replacement boxed struct");
    }

    public static void Inheritance()
    {
        var args = new Derived { NewItem = "derived" };
        Require((string)args.NewItem == "derived", "Public nonsealed inheritance");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Derived : AddingNewItemEventArgs;
}
