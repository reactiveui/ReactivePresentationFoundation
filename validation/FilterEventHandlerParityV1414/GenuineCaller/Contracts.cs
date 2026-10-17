using System.Reflection;
using System.Windows.Data;

#nullable disable annotations

public static class FilterEventHandlerReferenceCaller
{
    public static void Verify()
    {
        static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Filter delegate contract failed."); }
        var sender = new object();
        var item = new object();
        var eventArgs = (FilterEventArgs)Activator.CreateInstance(typeof(FilterEventArgs), BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { item }, null);
        FilterEventHandler handler = (actualSender, e) =>
        {
            Require(ReferenceEquals(actualSender, sender) && ReferenceEquals(e, eventArgs));
            Require(ReferenceEquals(e.Item, item) && e.Accepted);
            e.Accepted = false;
        };
        handler(sender: sender, e: eventArgs);
        Require(!eventArgs.Accepted);
        handler = (actualSender, e) => Require(actualSender is null && e is null);
        handler(sender: null, e: null);
        var order = new List<int>();
        FilterEventHandler first = (_, e) => { order.Add(1); e.Accepted = true; };
        FilterEventHandler last = (_, e) => { Require(e.Accepted); order.Add(2); e.Accepted = false; };
        var combined = first + last;
        combined(sender, eventArgs);
        Require(!eventArgs.Accepted && order.SequenceEqual(new[] { 1, 2 }));
        order.Clear();
        var failure = new ArgumentException("filter");
        FilterEventHandler failing = (_, _) => { order.Add(3); throw failure; };
        combined = first + failing + last;
        Exception caught = null;
        try { combined(sender, eventArgs); }
        catch (ArgumentException error) { caught = error; }
        Require(ReferenceEquals(caught, failure) && order.SequenceEqual(new[] { 1, 3 }));
        var type = typeof(FilterEventHandler);
        var invoke = type.GetMethod("Invoke");
        var parameters = invoke.GetParameters();
        Require(type.BaseType == typeof(MulticastDelegate) && type.IsPublic && type.IsSealed);
        Require(type.Assembly == typeof(FilterEventArgs).Assembly && type.Assembly.GetName().Name == "PresentationFramework");
        Require(invoke.ReturnType == typeof(void) && parameters.Length == 2);
        Require(parameters[0].ParameterType == typeof(object) && parameters[0].Name == "sender");
        Require(parameters[1].ParameterType == typeof(FilterEventArgs) && parameters[1].Name == "e");
    }
}
