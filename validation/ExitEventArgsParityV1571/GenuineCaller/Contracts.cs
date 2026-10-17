using System.Reflection;
using System.Windows;

public static class ExitReferenceCaller
{
    public static void Verify()
    {
        Shape();
        InitialCodes();
        Mutation();
        DelegateInvocation();
        DelegateErrors();
    }

    public static void Shape()
    {
        var type = typeof(ExitEventArgs);
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(EventArgs), "Public inheritable EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical PresentationFramework owner");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(constructors.Length == 1 && constructors[0].IsAssembly, "Only internal constructor");
        var parameters = constructors[0].GetParameters();
        Require(parameters.Length == 1 && parameters[0].Name == "exitCode" && parameters[0].ParameterType == typeof(int), "Canonical exitCode parameter");
        var property = type.GetProperty("ApplicationExitCode")!;
        Require(property.PropertyType == typeof(int) && property.GetMethod!.IsPublic && property.SetMethod!.IsPublic, "Public mutable int exit code");
        Require(!property.GetMethod.IsStatic && !property.GetMethod.IsVirtual && !property.SetMethod.IsStatic && !property.SetMethod.IsVirtual, "Instance nonvirtual accessors");
        var field = type.GetField("_exitCode", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Require(field.IsAssembly && field.FieldType == typeof(int) && !field.IsInitOnly, "Canonical mutable internal backing field");
        Require(!type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Any(m => m.Name is "Equals" or "GetHashCode" or "ToString"), "No value equality overrides");
        var handler = typeof(ExitEventHandler);
        var invoke = handler.GetMethod("Invoke")!;
        var args = invoke.GetParameters();
        Require(handler.IsPublic && handler.IsSealed && handler.BaseType == typeof(MulticastDelegate), "Public multicast delegate");
        Require(handler.Assembly == type.Assembly && invoke.ReturnType == typeof(void) && args.Length == 2, "Delegate owner and return type");
        Require(args[0].Name == "sender" && args[0].ParameterType == typeof(object) && args[1].Name == "e" && args[1].ParameterType == type, "Delegate canonical parameter names and types");
    }

    public static void InitialCodes()
    {
        foreach (var code in new[] { int.MinValue, -65536, -1, 0, 1, 255, 256, 65536, int.MaxValue })
        {
            var value = Create(code);
            Require(value.ApplicationExitCode == code, "All signed 32-bit initial codes pass through unchanged");
        }
    }

    public static void Mutation()
    {
        var value = Create(17);
        var other = Create(17);
        Require(!value.Equals(other), "Distinct args retain identity equality");
        foreach (var code in new[] { int.MaxValue, int.MaxValue, 0, 0, int.MinValue, -1, 256, 17 })
        {
            value.ApplicationExitCode = code;
            Require(value.ApplicationExitCode == code, "Repeated writes and resets pass through unchanged");
            Require(other.ApplicationExitCode == 17, "Independent per-instance storage");
        }
    }

    public static void DelegateInvocation()
    {
        var sender = new object();
        var value = Create(-42);
        var calls = new List<int>();
        ExitEventHandler first = (s, e) =>
        {
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "Sender and args identity preserved");
            calls.Add(1);
            e.ApplicationExitCode = int.MinValue;
        };
        ExitEventHandler second = (_, e) =>
        {
            Require(e.ApplicationExitCode == int.MinValue, "Later subscriber observes mutation");
            calls.Add(2);
            e.ApplicationExitCode = int.MaxValue;
        };
        var combined = first + second;
        combined(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2 }) && value.ApplicationExitCode == int.MaxValue, "Multicast order and shared mutable code");
        calls.Clear();
        combined -= second;
        combined!(sender, value);
        Require(calls.SequenceEqual(new[] { 1 }) && value.ApplicationExitCode == int.MinValue, "Delegate removal");
        ExitEventHandler acceptsNulls = (s, e) => Require(s is null && e is null, "Delegate accepts null inputs without validation");
        acceptsNulls(null!, null!);
    }

    public static void DelegateErrors()
    {
        var expected = new InvalidOperationException("subscriber failure");
        var reached = false;
        ExitEventHandler first = (_, e) => { e.ApplicationExitCode = -123; throw expected; };
        ExitEventHandler second = (_, _) => reached = true;
        var value = Create(0);
        try
        {
            (first + second)(null!, value);
            throw new Exception("Expected subscriber exception");
        }
        catch (InvalidOperationException actual)
        {
            Require(ReferenceEquals(expected, actual), "Subscriber exception propagates unchanged");
        }
        Require(value.ApplicationExitCode == -123 && !reached, "Mutation survives exception and later subscriber is skipped");
    }

    private static ExitEventArgs Create(int exitCode) =>
        (ExitEventArgs)typeof(ExitEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(int) }, null)!.Invoke(new object[] { exitCode });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
