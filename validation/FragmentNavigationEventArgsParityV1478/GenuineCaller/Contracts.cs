using System.Reflection;
using System.Windows.Navigation;

public static class FragmentNavigationReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Payloads();
        Flags();
        DelegateInvocation();
        DelegateErrors();
    }

    public static void Shape()
    {
        var type = typeof(FragmentNavigationEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Public inheritable EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical PresentationFramework owner");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(constructors.Length == 1 && constructors[0].IsAssembly, "Only internal constructor");
        var parameters = constructors[0].GetParameters();
        Require(parameters.Length == 2 && parameters[0].Name == "fragment" && parameters[0].ParameterType == typeof(string), "Fragment parameter");
        Require(parameters[1].Name == "Navigator" && parameters[1].ParameterType == typeof(object), "Canonical capitalized Navigator parameter");
        Require(!type.GetProperty("Fragment")!.CanWrite && !type.GetProperty("Navigator")!.CanWrite, "Read-only payload properties");
        Require(type.GetProperty("Handled")!.CanRead && type.GetProperty("Handled")!.CanWrite, "Mutable Handled");
        var invoke = typeof(FragmentNavigationEventHandler).GetMethod("Invoke")!;
        Require(invoke.ReturnType == typeof(void) && invoke.GetParameters()[0].Name == "sender" && invoke.GetParameters()[1].Name == "e", "Delegate signature");
        Require(typeof(FragmentNavigationEventHandler).BaseType == typeof(MulticastDelegate), "Multicast delegate base");
    }

    public static void Payloads()
    {
        foreach (var fragment in new string?[] { null, "", " ", "#section", "a%20b", "α/片段", "\0" })
        {
            foreach (var navigator in new object?[] { null, new object(), new Uri("https://example.org/#x"), 42 })
            {
                var value = Create(fragment, navigator);
                Require(ReferenceEquals(value.Fragment, fragment), "Fragment passed through without normalization or validation");
                Require(ReferenceEquals(value.Navigator, navigator), "Navigator retained by identity including null and boxing");
                Require(!value.Handled, "Handled defaults false");
            }
        }
    }

    public static void Flags()
    {
        var fragment = new string('x', 4);
        var navigator = new object();
        var value = Create(fragment, navigator);
        var other = Create(fragment, navigator);
        foreach (var handled in new[] { true, true, false, false, true, false })
        {
            value.Handled = handled;
            Require(value.Handled == handled, "Handled supports repeated writes and reset");
            Require(!other.Handled, "Handled is independent per instance");
            Require(ReferenceEquals(fragment, value.Fragment) && ReferenceEquals(navigator, value.Navigator), "Handled preserves payload identity");
        }
    }

    public static void DelegateInvocation()
    {
        var sender = new object();
        var value = Create("anchor", sender);
        var calls = new List<int>();
        FragmentNavigationEventHandler first = (s, e) =>
        {
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "Exact sender and args passed through");
            calls.Add(1);
            e.Handled = true;
        };
        FragmentNavigationEventHandler second = (_, e) =>
        {
            Require(e.Handled, "Later subscriber observes prior mutation");
            calls.Add(2);
            e.Handled = false;
        };
        var combined = first + second;
        combined(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2 }) && !value.Handled, "Multicast invocation order and shared mutable args");
        calls.Clear();
        combined -= second;
        combined!(sender, value);
        Require(calls.SequenceEqual(new[] { 1 }) && value.Handled, "Delegate removal retains first subscriber");
        FragmentNavigationEventHandler acceptsNulls = (s, e) => Require(s is null && e is null, "Delegate does not validate null inputs");
        acceptsNulls(null!, null!);
    }

    public static void DelegateErrors()
    {
        var expected = new InvalidOperationException("subscriber failure");
        var reached = false;
        FragmentNavigationEventHandler first = (_, e) => { e.Handled = true; throw expected; };
        FragmentNavigationEventHandler second = (_, _) => reached = true;
        var value = Create(null, null);
        try
        {
            (first + second)(null!, value);
            throw new Exception("Expected subscriber exception");
        }
        catch (InvalidOperationException actual)
        {
            Require(ReferenceEquals(expected, actual), "Subscriber exception propagates unchanged");
        }
        Require(value.Handled && !reached, "Mutation survives exception and later subscriber is skipped");
    }

    private static FragmentNavigationEventArgs Create(string? fragment, object? navigator) =>
        (FragmentNavigationEventArgs)typeof(FragmentNavigationEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(object) }, null)!.Invoke(new object?[] { fragment, navigator });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
