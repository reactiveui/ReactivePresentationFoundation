using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using TUnit.Core;

namespace KeyboardInputProviderAcquireFocusParity.FocusedTests;

/// <summary>Exercises the complete passive payload and handler contract.</summary>
public sealed class KeyboardInputProviderAcquireFocusTests
{
    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The constructor preserves the inherited device and timestamp and both Boolean states.</summary>
    [Test]
    [Arguments(false, int.MinValue)]
    [Arguments(false, -1)]
    [Arguments(true, 0)]
    [Arguments(true, int.MaxValue)]
    public void ConstructorPreservesAllState(bool acquired, int timestamp)
    {
        KeyboardDevice device = Keyboard.PrimaryDevice;
        var args = new KeyboardInputProviderAcquireFocusEventArgs(device, timestamp, acquired);

        Require(ReferenceEquals(args.KeyboardDevice, device), "KeyboardDevice must preserve constructor identity.");
        Require(ReferenceEquals(args.Device, device), "Inherited Device must preserve constructor identity.");
        Require(args.Timestamp == timestamp, "Inherited Timestamp must preserve every Int32 value.");
        Require(args.FocusAcquired == acquired, "FocusAcquired must preserve both Boolean values.");
        Require(args.RoutedEvent is null, "The base routed-event slot must retain its default value.");
        Require(args.Source is null && args.OriginalSource is null, "The base source slots must retain their default values.");
        Require(!args.Handled, "The base handled state must retain its default value.");
    }

    /// <summary>The inherited constructor validation rejects a null keyboard before publishing state.</summary>
    [Test]
    public void NullKeyboardPreservesBaseValidation()
    {
        Exception failure = Capture(() => _ = new KeyboardInputProviderAcquireFocusEventArgs(null!, 17, true));
        Require(failure is ArgumentNullException { ParamName: "inputDevice" }, "Null keyboard validation must be inherited unchanged from InputEventArgs.");
    }

    /// <summary>A derived probe exercises typed protected dispatch, multicast order and failure behavior.</summary>
    [Test]
    public void ProtectedDispatchPreservesTypedDelegateSemantics()
    {
        var sender = new object();
        var args = new DispatchProbe(Keyboard.PrimaryDevice, 42, true);
        object? observedSender = null;
        KeyboardInputProviderAcquireFocusEventArgs? observedArgs = null;
        var order = new List<int>();
        KeyboardInputProviderAcquireFocusEventHandler first = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            observedArgs = eventArgs;
            order.Add(1);
        };
        KeyboardInputProviderAcquireFocusEventHandler second = (_, eventArgs) =>
        {
            Require(ReferenceEquals(eventArgs, args), "Later multicast handlers must receive the same payload.");
            order.Add(2);
        };

        args.Dispatch(first + second, sender);
        Require(ReferenceEquals(observedSender, sender), "Dispatch must preserve sender identity.");
        Require(ReferenceEquals(observedArgs, args), "Dispatch must preserve payload identity.");
        Require(order.SequenceEqual([1, 2]), "Dispatch must preserve multicast order.");

        observedSender = sender;
        KeyboardInputProviderAcquireFocusEventHandler nullSender = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            Require(ReferenceEquals(eventArgs, args), "Null-sender dispatch must preserve payload identity.");
        };
        args.Dispatch(nullSender, null!);
        Require(observedSender is null, "A null sender must pass through unchanged.");

        var expected = new InvalidOperationException("handler failure");
        KeyboardInputProviderAcquireFocusEventHandler throwing = (_, _) => throw expected;
        Require(ReferenceEquals(Capture(() => args.Dispatch(throwing, sender)), expected), "Handler exceptions must propagate by identity.");
        Require(Capture(() => args.Dispatch(new RoutedEventHandler((_, _) => { }), sender)) is InvalidCastException, "A wrong delegate type must fail at the canonical typed cast.");
        Require(Capture(() => args.Dispatch(null!, sender)) is NullReferenceException, "A null handler must fail at delegate invocation.");
    }

    /// <summary>The payload and delegate expose the exact WPF 10.0.13 reflection shape.</summary>
    [Test]
    public void ReflectionShapeIsExact()
    {
        Type payload = typeof(KeyboardInputProviderAcquireFocusEventArgs);
        Require(payload.Assembly.GetName().Name == "PresentationCore", "Payload owner must be PresentationCore.");
        Require(payload.FullName == "System.Windows.Input.KeyboardInputProviderAcquireFocusEventArgs", "Payload full name must match.");
        Require(payload.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit), "Payload type flags must match.");
        Require(payload.BaseType == typeof(KeyboardEventArgs), "Payload direct base must match.");
        Require(payload.GetInterfaces().Select(static value => value.FullName).SequenceEqual(typeof(KeyboardEventArgs).GetInterfaces().Select(static value => value.FullName)), "Payload must not add interfaces.");

        ConstructorInfo constructor = payload.GetConstructors(DeclaredMembers).Single();
        Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Constructor flags must match.");
        VerifyParameters(constructor, [typeof(KeyboardDevice), typeof(int), typeof(bool)], ["keyboard", "timestamp", "focusAcquired"]);

        PropertyInfo property = payload.GetProperties(DeclaredMembers).Single();
        Require(property.Name == nameof(KeyboardInputProviderAcquireFocusEventArgs.FocusAcquired) && property.PropertyType == typeof(bool), "Property identity must match.");
        Require(property.Attributes == PropertyAttributes.None && property.SetMethod is null && property.GetIndexParameters().Length == 0, "Property shape must match.");
        Require(property.GetMethod!.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "Getter flags must match.");
        Require(!property.GetMethod.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false), "The getter must be explicit.");

        FieldInfo field = payload.GetFields(DeclaredMembers).Single();
        Require(field.Name == "_focusAcquired" && field.FieldType == typeof(bool), "Private storage identity must match.");
        Require(field.Attributes == FieldAttributes.Private && !field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false), "Private storage flags must match.");

        MethodInfo dispatch = payload.GetMethod("InvokeEventHandler", DeclaredMembers)!;
        Require(dispatch.Attributes == (MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig), "Dispatch flags must match.");
        Require(dispatch.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "Dispatch must override the routed-event hook.");
        VerifyParameters(dispatch, [typeof(Delegate), typeof(object)], ["genericHandler", "genericTarget"]);
        Require(payload.GetMethods(DeclaredMembers).Length == 2 && payload.GetEvents(DeclaredMembers).Length == 0 && payload.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "Payload declared-member closure must match.");
        Require(payload.TypeInitializer is null, "Payload must not introduce a static constructor.");

        Type handler = typeof(KeyboardInputProviderAcquireFocusEventHandler);
        Require(handler.Assembly == payload.Assembly && handler.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "Delegate owner and flags must match.");
        Require(handler.BaseType == typeof(MulticastDelegate), "Delegate base type must match.");
        ConstructorInfo delegateConstructor = handler.GetConstructors(DeclaredMembers).Single();
        VerifyParameters(delegateConstructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        VerifyDelegateMethod(handler.GetMethod("Invoke", DeclaredMembers)!, typeof(void), [typeof(object), payload], ["sender", "e"]);
        VerifyDelegateMethod(handler.GetMethod("BeginInvoke", DeclaredMembers)!, typeof(IAsyncResult), [typeof(object), payload, typeof(AsyncCallback), typeof(object)], ["sender", "e", "callback", "object"]);
        VerifyDelegateMethod(handler.GetMethod("EndInvoke", DeclaredMembers)!, typeof(void), [typeof(IAsyncResult)], ["result"]);
        Require(handler.GetMethods(DeclaredMembers).Length == 3 && handler.GetFields(DeclaredMembers).Length == 0 && handler.GetProperties(DeclaredMembers).Length == 0 && handler.GetEvents(DeclaredMembers).Length == 0, "Delegate declared-member closure must match.");

        var nullability = new NullabilityInfoContext();
        foreach (ParameterInfo parameter in handler.GetMethods(DeclaredMembers).SelectMany(static method => method.GetParameters()).Where(static parameter => !parameter.ParameterType.IsValueType))
        {
            Require(nullability.Create(parameter).ReadState == NullabilityState.Unknown, parameter.Member.Name + " reference parameters must remain nullable-oblivious.");
        }
    }

    private static void VerifyDelegateMethod(MethodInfo method, Type returnType, Type[] parameterTypes, string[] parameterNames)
    {
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot), method.Name + " flags must match.");
        Require(method.MethodImplementationFlags == MethodImplAttributes.Runtime && method.GetMethodBody() is null, method.Name + " must be runtime implemented.");
        Require(method.ReturnType == returnType, method.Name + " return type must match.");
        VerifyParameters(method, parameterTypes, parameterNames);
    }

    private static void VerifyParameters(MethodBase method, Type[] parameterTypes, string[] parameterNames)
    {
        ParameterInfo[] parameters = method.GetParameters();
        Require(parameters.Length == parameterTypes.Length && parameters.Length == parameterNames.Length, method.Name + " arity must match.");
        for (int index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].ParameterType == parameterTypes[index], method.Name + " parameter type must match.");
            Require(parameters[index].Name == parameterNames[index], method.Name + " parameter name must match.");
            Require(parameters[index].Attributes == ParameterAttributes.None, method.Name + " parameter flags must remain empty.");
        }
    }

    private static Exception Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected an exception.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class DispatchProbe(KeyboardDevice keyboard, int timestamp, bool focusAcquired)
        : KeyboardInputProviderAcquireFocusEventArgs(keyboard, timestamp, focusAcquired)
    {
        internal void Dispatch(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
