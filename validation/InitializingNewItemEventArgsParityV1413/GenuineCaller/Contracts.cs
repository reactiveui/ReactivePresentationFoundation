using System.Windows.Controls;

public static class InitializingNewItemEventArgsReferenceCaller
{
    public static void Verify()
    {
        Construction();
        NullItem();
        ReferenceIdentity();
        ValueIdentity();
        Inheritance();
    }

    public static void Construction()
    {
        var item = new object();
        var args = new InitializingNewItemEventArgs(newItem: item);
        Require(args is EventArgs, "EventArgs inheritance");
        Require(ReferenceEquals(item, args.NewItem), "Constructor item identity");
        Require(args.GetType().Assembly.GetName().Name == "PresentationFramework", "Physical PF owner");
    }

    public static void NullItem()
    {
        var args = new InitializingNewItemEventArgs(null);
        Require(args.NewItem is null, "Null accepted by constructor");
        Require(args.NewItem is null, "Repeated getter preserves null");
    }

    public static void ReferenceIdentity()
    {
        var item = new List<int> { 1 };
        var args = new InitializingNewItemEventArgs(item);
        Require(ReferenceEquals(item, args.NewItem), "Reference identity");
        item.Add(2);
        Require(((List<int>)args.NewItem).Count == 2, "Mutable reference is retained without copying");
        var other = new InitializingNewItemEventArgs(new object());
        Require(!ReferenceEquals(args.NewItem, other.NewItem), "Independent instance state");
        Require(ReferenceEquals(item, args.NewItem), "Repeated getter identity");
    }

    public static void ValueIdentity()
    {
        object boxed = 42;
        var args = new InitializingNewItemEventArgs(boxed);
        Require(ReferenceEquals(boxed, args.NewItem), "Box identity");
        Require((int)args.NewItem == 42, "Boxed integer value");
        var timestamp = new InitializingNewItemEventArgs(DateTime.UnixEpoch);
        Require((DateTime)timestamp.NewItem == DateTime.UnixEpoch, "Boxed struct value");
    }

    public static void Inheritance()
    {
        var item = new object();
        var args = new Derived(item);
        Require(ReferenceEquals(item, args.NewItem), "Public nonsealed inheritance and base constructor");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Derived(object newItem) : InitializingNewItemEventArgs(newItem);
}
