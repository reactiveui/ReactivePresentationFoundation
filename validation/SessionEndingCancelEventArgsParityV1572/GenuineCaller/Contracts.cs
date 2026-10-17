using System.ComponentModel;
using System.Reflection;
using System.Windows;

public static class SessionEndingReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Reasons();
        Cancellation();
        DelegateInvocation();
        DelegateErrors();
    }

    public static void Shape()
    {
        var type = typeof(SessionEndingCancelEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(CancelEventArgs), "Public inheritable CancelEventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical PresentationFramework owner");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(constructors.Length == 1 && constructors[0].IsAssembly, "Only internal constructor");
        var parameters = constructors[0].GetParameters();
        Require(parameters.Length == 1 && parameters[0].Name == "reasonSessionEnding" && parameters[0].ParameterType == typeof(ReasonSessionEnding), "Canonical reason parameter");
        var reason = type.GetProperty("ReasonSessionEnding")!;
        Require(reason.CanRead && !reason.CanWrite && reason.GetMethod!.IsPublic && reason.GetMethod.GetCustomAttributesData().All(a => a.AttributeType.FullName != "System.Runtime.CompilerServices.CompilerGeneratedAttribute"), "Explicit read-only reason getter without compiler-generated annotation");
        Require(type.GetProperty("Cancel")!.DeclaringType == typeof(CancelEventArgs), "Cancel inherited from CancelEventArgs");
        var invoke = typeof(SessionEndingCancelEventHandler).GetMethod("Invoke")!;
        var args = invoke.GetParameters();
        Require(invoke.ReturnType == typeof(void) && args.Length == 2 && args[0].Name == "sender" && args[0].ParameterType == typeof(object) && args[1].Name == "e" && args[1].ParameterType == type, "Delegate signature");
        Require(typeof(SessionEndingCancelEventHandler).BaseType == typeof(MulticastDelegate), "Multicast delegate base");
    }

    public static void Reasons()
    {
        // Every underlying byte, including undefined enum values, must survive unchanged.
        for (var raw = 0; raw <= byte.MaxValue; raw++)
        {
            var reason = (ReasonSessionEnding)raw;
            var value = Create(reason);
            Require(value.ReasonSessionEnding == reason && !value.Cancel, "Unvalidated reason retention and default cancellation");
        }
    }

    public static void Cancellation()
    {
        foreach (var reason in new[] { ReasonSessionEnding.Logoff, ReasonSessionEnding.Shutdown, (ReasonSessionEnding)255 })
        {
            var value = Create(reason);
            var other = Create(reason);
            CancelEventArgs baseView = value;
            foreach (var cancel in new[] { true, true, false, false, true, false })
            {
                baseView.Cancel = cancel;
                Require(value.Cancel == cancel && !other.Cancel, "Inherited cancellation resets and is independent per instance");
                Require(value.ReasonSessionEnding == reason, "Cancellation preserves reason");
            }
        }
    }

    public static void DelegateInvocation()
    {
        var sender = new object();
        var value = Create(ReasonSessionEnding.Shutdown);
        var calls = new List<int>();
        SessionEndingCancelEventHandler first = (s, e) =>
        {
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "Exact sender and args identity");
            calls.Add(1);
            e.Cancel = true;
        };
        SessionEndingCancelEventHandler second = (_, e) =>
        {
            Require(e.Cancel && e.ReasonSessionEnding == ReasonSessionEnding.Shutdown, "Later subscriber observes cancellation and reason");
            calls.Add(2);
            e.Cancel = false;
        };
        var combined = first + second;
        combined(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2 }) && !value.Cancel, "Multicast order and shared cancellation");
        calls.Clear();
        combined -= second;
        combined!(sender, value);
        Require(calls.SequenceEqual(new[] { 1 }) && value.Cancel, "Delegate removal");
        SessionEndingCancelEventHandler acceptsNulls = (s, e) => Require(s is null && e is null, "Delegate performs no null validation");
        acceptsNulls(null!, null!);
    }

    public static void DelegateErrors()
    {
        var expected = new InvalidOperationException("subscriber failure");
        var reached = false;
        SessionEndingCancelEventHandler first = (_, e) => { e.Cancel = true; throw expected; };
        SessionEndingCancelEventHandler second = (_, _) => reached = true;
        var value = Create(ReasonSessionEnding.Logoff);
        try
        {
            (first + second)(null!, value);
            throw new Exception("Expected subscriber exception");
        }
        catch (InvalidOperationException actual)
        {
            Require(ReferenceEquals(expected, actual), "Subscriber exception propagates unchanged");
        }
        Require(value.Cancel && !reached && value.ReasonSessionEnding == ReasonSessionEnding.Logoff, "Mutation survives exception, reason is stable, later subscriber skipped");
    }

    private static SessionEndingCancelEventArgs Create(ReasonSessionEnding reason) =>
        (SessionEndingCancelEventArgs)typeof(SessionEndingCancelEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(ReasonSessionEnding) }, null)!.Invoke(new object[] { reason });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
