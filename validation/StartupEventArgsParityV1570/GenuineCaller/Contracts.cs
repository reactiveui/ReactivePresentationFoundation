using System.Reflection;
using System.Windows;

public static class StartupReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Arguments();
        DefaultAction();
        DelegateInvocation();
        DelegateErrors();
    }

    public static void Shape()
    {
        var type = typeof(StartupEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Public inheritable EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical PresentationFramework owner");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(constructors.Length == 1 && constructors[0].IsAssembly && constructors[0].GetParameters().Length == 0, "Only internal parameterless constructor");
        var property = type.GetProperty("Args")!;
        Require(property.PropertyType == typeof(string[]) && property.CanRead && !property.CanWrite, "Read-only string array Args");
        var invoke = typeof(StartupEventHandler).GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        Require(invoke.ReturnType == typeof(void) && parameters.Length == 2 && parameters[0].Name == "sender" && parameters[0].ParameterType == typeof(object) && parameters[1].Name == "e" && parameters[1].ParameterType == type, "Delegate signature");
        Require(typeof(StartupEventHandler).BaseType == typeof(MulticastDelegate), "Multicast delegate base");
    }

    public static void Arguments()
    {
        var value = Create();
        var field = typeof(StartupEventArgs).GetField("_args", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Require(field.GetValue(value) is null, "Arguments are initially lazy");
        var expected = Environment.GetCommandLineArgs().Skip(1).ToArray();
        var actual = value.Args;
        Require(actual.SequenceEqual(expected), "Exact process arguments excluding executable");
        Require(ReferenceEquals(actual, field.GetValue(value)) && ReferenceEquals(actual, value.Args), "Array is cached without cloning");
        var other = Create();
        Require(other.Args.SequenceEqual(expected) && !ReferenceEquals(actual, other.Args), "Independent per-instance array");
        if (actual.Length != 0)
        {
            var original = actual[0];
            actual[0] = "changed startup argument";
            Require(value.Args[0] == "changed startup argument" && other.Args[0] == expected[0], "Caller mutation persists only on this instance");
            actual[0] = original;
        }
        Require(Environment.GetCommandLineArgs().Skip(1).SequenceEqual(expected), "No mutation of environment argument storage");
    }

    public static void DefaultAction()
    {
        var property = typeof(StartupEventArgs).GetProperty("PerformDefaultAction", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Require(property.GetMethod!.IsAssembly && property.SetMethod!.IsAssembly, "Default action stays internal");
        var value = Create();
        var other = Create();
        Require((bool)property.GetValue(value)! && (bool)property.GetValue(other)!, "Default action starts true");
        foreach (var next in new[] { false, false, true, true, false })
        {
            property.SetValue(value, next);
            Require((bool)property.GetValue(value)! == next && (bool)property.GetValue(other)!, "Flag supports repeated writes, reset, and independent instances");
        }
    }

    public static void DelegateInvocation()
    {
        var sender = new object();
        var value = Create();
        var calls = new List<int>();
        StartupEventHandler first = (s, e) =>
        {
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "Exact sender and args identity");
            calls.Add(1);
        };
        StartupEventHandler second = (_, e) => { Require(ReferenceEquals(e.Args, value.Args), "Subscribers share cached arguments"); calls.Add(2); };
        var combined = first + second;
        combined(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast invocation order");
        calls.Clear();
        combined -= second;
        combined!(sender, value);
        Require(calls.SequenceEqual(new[] { 1 }), "Delegate removal");
        StartupEventHandler acceptsNulls = (s, e) => Require(s is null && e is null, "Null inputs pass through");
        acceptsNulls(null!, null!);
    }

    public static void DelegateErrors()
    {
        var expected = new InvalidOperationException("subscriber failure");
        var reached = false;
        StartupEventHandler first = (_, _) => throw expected;
        StartupEventHandler second = (_, _) => reached = true;
        try
        {
            (first + second)(null!, Create());
            throw new Exception("Expected subscriber exception");
        }
        catch (InvalidOperationException actual)
        {
            Require(ReferenceEquals(expected, actual), "Subscriber exception propagates unchanged");
        }
        Require(!reached, "Later subscriber skipped after exception");
    }

    private static StartupEventArgs Create() => (StartupEventArgs)Activator.CreateInstance(typeof(StartupEventArgs), nonPublic: true)!;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
