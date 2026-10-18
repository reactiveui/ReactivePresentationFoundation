// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Input;

namespace RoutedEventDispatchV3152.Focused;

/// <summary>Provides reflection, delegate and route probes for the focused dispatch contracts.</summary>
public sealed partial class Contracts
{
    /// <summary>The binding flags for the complete declared public surface.</summary>
    private const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The binding flags for canonical internal instance members.</summary>
    private const BindingFlags InternalInstance = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>The number of public properties on canonical handler information.</summary>
    private const int InfoPropertyCount = 2;

    /// <summary>The number of public methods on each canonical routed contract.</summary>
    private const int PublicMethodCount = 7;

    /// <summary>The number of public constructors on canonical routed event data.</summary>
    private const int ArgsConstructorCount = 3;

    /// <summary>The number of public properties on canonical routed event data.</summary>
    private const int ArgsPropertyCount = 4;

    /// <summary>The last marker in the multicast stopping-order trace.</summary>
    private const int LastTraceValue = 3;

    /// <summary>The old value in a real typed property-change payload.</summary>
    private const int OldPropertyValue = 3;

    /// <summary>The new value in a real typed property-change payload.</summary>
    private const int NewPropertyValue = 7;

    /// <summary>The expected count after two successful callback invocations.</summary>
    private const int TwoCalls = 2;

    /// <summary>The expected count after three successful callback invocations.</summary>
    private const int ThreeCalls = 3;

    /// <summary>The expected count after four successful callback invocations.</summary>
    private const int FourCalls = 4;

    /// <summary>The expected count after all three multicast delegate shapes run.</summary>
    private const int SixCalls = 6;

    /// <summary>The expected count after successful recovery from delegate-shape failures.</summary>
    private const int SevenCalls = 7;

    /// <summary>The wheel delta transported by the input route.</summary>
    private const int WheelDelta = 120;

    /// <summary>The routed text input value.</summary>
    private const string ValueText = "value";

    /// <summary>The original delegate trace marker.</summary>
    private const string DelegateTrace = "delegate";

    /// <summary>The outer adapter trace marker.</summary>
    private const string OuterAdapterTrace = "outer adapter";

    /// <summary>The inner adapter trace marker.</summary>
    private const string InnerAdapterTrace = "inner adapter";

    /// <summary>The child class handler trace marker.</summary>
    private const string ChildClassTrace = "child class";

    /// <summary>The parent class handler trace marker.</summary>
    private const string ParentClassTrace = "parent class";

    /// <summary>The handled reset trace marker.</summary>
    private const string ResetTrace = "reset";

    /// <summary>The parent handler trace marker.</summary>
    private const string ParentTrace = "parent";

    /// <summary>The canonical assembly-internal two-argument invocation bridge.</summary>
    private static readonly MethodInfo _coreMethod = typeof(RoutedEventArgs).GetMethod(
        "InvokeHandler",
        InternalInstance,
        null,
        [typeof(Delegate), typeof(object)],
        null)!;

    /// <summary>The existing RPF registration-adapter invocation bridge.</summary>
    private static readonly MethodInfo _adapterMethod = typeof(RoutedEventArgs).GetMethod(
        "InvokeHandler",
        InternalInstance,
        null,
        [typeof(Delegate), typeof(object), typeof(EventHandler<RoutedEventArgs>)],
        null)!;

    /// <summary>The independent canonical Boolean invocation flag.</summary>
    private static readonly PropertyInfo _invocationFlag = typeof(RoutedEventArgs).GetProperty("InvokingHandler", InternalInstance)!;

    /// <summary>The canonical assembly-internal handler-information constructor.</summary>
    private static readonly ConstructorInfo _infoConstructor = typeof(RoutedEventHandlerInfo).GetConstructor(
        InternalInstance,
        null,
        [typeof(Delegate), typeof(bool)],
        null)!;

    /// <summary>The canonical assembly-internal handled-eligibility invocation method.</summary>
    private static readonly MethodInfo _infoMethod = typeof(RoutedEventHandlerInfo).GetMethod("InvokeHandler", InternalInstance)!;

    /// <summary>Represents a custom delegate requiring the virtual event-data hook.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private delegate void CustomHandler(object sender, RoutedEventArgs args);

    /// <summary>Checks physical ownership, type flags and the absence of extra public members.</summary>
    /// <param name="type">The candidate handler-information type.</param>
    private static void VerifyInfoType(Type type)
    {
        Require(type.Assembly.GetName().Name == "PresentationCore" && ReferenceEquals(type.Assembly, typeof(RoutedEventArgs).Assembly));
        Require(type.BaseType == typeof(ValueType) && type.IsPublic && type.IsSealed && type.IsLayoutSequential && !type.IsEnum);
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit));
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0);
        Require(type.GetConstructors(DeclaredPublic).Length == 0 && type.GetFields(DeclaredPublic).Length == 0);
        Require(type.GetEvents(DeclaredPublic).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0);
        VerifyArgsSurface();
    }

    /// <summary>Checks both handler-information properties and their oblivious nullability.</summary>
    /// <param name="type">The candidate handler-information type.</param>
    private static void VerifyInfoProperties(Type type)
    {
        var properties = type.GetProperties(DeclaredPublic);
        Require(properties.Length == InfoPropertyCount);
        var nullable = new NullabilityInfoContext();
        foreach (var property in properties)
        {
            var getter = property.GetMethod;
            Require(property.SetMethod is null && getter?.IsPublic == true && !getter.IsStatic);
            Require(property.GetIndexParameters().Length == 0 && property.GetCustomAttributesData().Count == 0);
            Require(getter!.GetCustomAttributesData().Count == 0);
            Require(property.PropertyType.IsValueType || nullable.Create(property).ReadState == NullabilityState.Unknown);
        }

        Require(type.GetProperty(nameof(RoutedEventHandlerInfo.Handler))!.PropertyType == typeof(Delegate));
        Require(type.GetProperty(nameof(RoutedEventHandlerInfo.InvokeHandledEventsToo))!.PropertyType == typeof(bool));
    }

    /// <summary>Checks exact handler-information method flags, names, types and parameter names.</summary>
    /// <param name="type">The candidate handler-information type.</param>
    private static void VerifyInfoMethods(Type type)
    {
        const MethodAttributes Ordinary = MethodAttributes.Public | MethodAttributes.HideBySig;
        const MethodAttributes Override = Ordinary | MethodAttributes.Virtual;
        const MethodAttributes Getter = Ordinary | MethodAttributes.SpecialName;
        const MethodAttributes Operator = Getter | MethodAttributes.Static;
        Require(type.GetMethods(DeclaredPublic).Length == PublicMethodCount);
        CheckMethod(type.GetMethod(nameof(Equals), [typeof(object)])!, Override, typeof(bool), ["obj"], [typeof(object)]);
        CheckMethod(type.GetMethod(nameof(Equals), [type])!, Ordinary, typeof(bool), ["handlerInfo"], [type]);
        CheckMethod(type.GetMethod(nameof(GetHashCode))!, Override, typeof(int), [], []);
        CheckMethod(type.GetMethod("get_Handler")!, Getter, typeof(Delegate), [], []);
        CheckMethod(type.GetMethod("get_InvokeHandledEventsToo")!, Getter, typeof(bool), [], []);
        foreach (var name in new[] { "op_Equality", "op_Inequality" })
        {
            CheckMethod(type.GetMethod(name)!, Operator, typeof(bool), ["handlerInfo1", "handlerInfo2"], [type, type]);
        }
    }

    /// <summary>Checks the canonical internal bridge separately from the public metadata contract.</summary>
    /// <param name="type">The candidate handler-information type.</param>
    private static void VerifyInternalBridge(Type type)
    {
        Require(_infoConstructor.IsAssembly && !_infoConstructor.IsPublic);
        CheckParameterNames(_infoConstructor.GetParameters(), ["handler", "handledEventsToo"]);
        Require(_infoMethod.IsAssembly && !_infoMethod.IsStatic && _infoMethod.ReturnType == typeof(void));
        CheckParameterNames(_infoMethod.GetParameters(), ["target", "routedEventArgs"]);
        Require(type.GetMethod("Clear", InternalInstance) is null);
        Require(_coreMethod.IsAssembly && !_coreMethod.IsVirtual && _coreMethod.ReturnType == typeof(void));
        CheckParameterNames(_coreMethod.GetParameters(), ["handler", "target"]);
        var nullable = new NullabilityInfoContext();
        foreach (var parameter in _coreMethod.GetParameters())
        {
            Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown);
        }
    }

    /// <summary>Checks the canonical routed-event-data public and protected declarations.</summary>
    private static void VerifyArgsSurface()
    {
        var type = typeof(RoutedEventArgs);
        Require(type.BaseType == typeof(EventArgs) && type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit));
        Require(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0);
        Require(type.GetFields(DeclaredPublic).Length == 0 && type.GetEvents(DeclaredPublic).Length == 0);
        Require(type.GetConstructors(DeclaredPublic).Length == ArgsConstructorCount);
        Require(type.GetProperties(DeclaredPublic).Length == ArgsPropertyCount && type.GetMethods(DeclaredPublic).Length == PublicMethodCount);
        VerifyArgsConstructors(type);
        const MethodAttributes Getter = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        const MethodAttributes Hook = MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot;
        CheckMethod(type.GetMethod("get_RoutedEvent")!, Getter, typeof(RoutedEvent), [], []);
        CheckMethod(type.GetMethod("set_RoutedEvent")!, Getter, typeof(void), [ValueText], [typeof(RoutedEvent)]);
        CheckMethod(type.GetMethod("get_Source")!, Getter, typeof(object), [], []);
        CheckMethod(type.GetMethod("set_Source")!, Getter, typeof(void), [ValueText], [typeof(object)]);
        CheckMethod(type.GetMethod("get_OriginalSource")!, Getter, typeof(object), [], []);
        CheckMethod(type.GetMethod("get_Handled")!, Getter, typeof(bool), [], []);
        CheckMethod(type.GetMethod("set_Handled")!, Getter, typeof(void), [ValueText], [typeof(bool)]);
        CheckMethod(type.GetMethod("OnSetSource", InternalInstance)!, Hook, typeof(void), ["source"], [typeof(object)]);
        CheckMethod(type.GetMethod("InvokeEventHandler", InternalInstance)!, Hook, typeof(void), ["genericHandler", "genericTarget"], [typeof(Delegate), typeof(object)]);
    }

    /// <summary>Checks constructor parameter names, attributes and oblivious reference nullability.</summary>
    /// <param name="type">The routed-event-data type.</param>
    private static void VerifyArgsConstructors(Type type)
    {
        foreach (var constructor in type.GetConstructors(DeclaredPublic))
        {
            Require(constructor.GetCustomAttributesData().Count == 0);
            var parameters = constructor.GetParameters();
            if (parameters.Length == 0)
            {
                continue;
            }

            Require(parameters[0].Name == "routedEvent" && parameters[0].ParameterType == typeof(RoutedEvent));
            if (parameters.Length == InfoPropertyCount)
            {
                Require(parameters[1].Name == "source" && parameters[1].ParameterType == typeof(object));
            }

            foreach (var parameter in parameters)
            {
                CheckParameterMetadata(parameter);
            }
        }
    }

    /// <summary>Checks each handled-preference pairing for two delegate values.</summary>
    /// <param name="left">The first delegate.</param>
    /// <param name="right">The second delegate.</param>
    private static void VerifyFlagPairs(Delegate? left, Delegate? right)
    {
        foreach (var leftFlag in new[] { false, true })
        {
            foreach (var rightFlag in new[] { false, true })
            {
                var x = Info(left, leftFlag);
                var y = Info(right, rightFlag);
                var expected = left == right && leftFlag == rightFlag;
                Require(ReferenceEquals(x.Handler, left) && x.InvokeHandledEventsToo == leftFlag);
                Require(x.Equals(y) == expected && x.Equals((object)y) == expected);
                Require((x == y) == expected && (x != y) != expected);
                if (expected)
                {
                    Require(x.GetHashCode() == y.GetHashCode());
                    Require(new HashSet<RoutedEventHandlerInfo> { x }.Contains(y));
                    Require(new Dictionary<RoutedEventHandlerInfo, string> { [x] = "retained" }[y] == "retained");
                }
            }
        }
    }

    /// <summary>Checks eligibility and hook bypass for one handled-state combination.</summary>
    /// <param name="target">The event sender.</param>
    /// <param name="handled">Whether the event is already handled.</param>
    /// <param name="handledToo">Whether the registration receives handled events.</param>
    [SuppressMessage("Maintainability", "CA1508", Justification = "Callbacks update captured counters; dataflow analysis does not track callback writes.")]
    private static void VerifyEligibility(object target, bool handled, bool handledToo)
    {
        var args = new DispatchArgs(Event()) { Handled = handled, SkipBase = true };
        var directCalls = 0;
        args.BeforeBase = static (_, _) => throw new InvalidOperationException("Routed delegates must bypass the virtual hook here.");
        RoutedEventHandler direct = (sender, e) =>
        {
            Require(ReferenceEquals(sender, target) && ReferenceEquals(e, args));
            directCalls++;
        };
        Invoke(Info(direct, handledToo), target, args);
        var expectedCalls = !handled || handledToo ? 1 : 0;
        Require(directCalls == expectedCalls && args.Seen.Count == 0);
        var customCalls = 0;
        CustomHandler custom = static (_, _) => throw new InvalidOperationException("The override owns this dispatch.");
        args.BeforeBase = (handler, sender) =>
        {
            Require(ReferenceEquals(handler, custom) && ReferenceEquals(sender, target) && Flag(args));
            customCalls++;
        };
        Invoke(Info(custom, handledToo), target, args);
        Require(customCalls == expectedCalls);
        Require(args.Seen.Count == customCalls && !Flag(args));
    }

    /// <summary>Checks direct, compatible, custom and malformed delegate dispatch and recovery.</summary>
    /// <param name="args">The routed event data.</param>
    /// <param name="sender">The event sender.</param>
    [SuppressMessage("Maintainability", "CA1508", Justification = "Delegates update the captured invocation count; dataflow analysis does not track callback writes.")]
    private static void VerifyDelegateShapes(DispatchArgs args, object sender)
    {
        var calls = 0;
        RoutedEventHandler direct = (target, e) =>
        {
            Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args) && Flag(args));
            calls++;
        };
        args.CallBase(direct + direct, sender);
        EventHandler<RoutedEventArgs> compatibility = (target, e) =>
        {
            Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args) && Flag(args));
            calls++;
        };
        args.CallBase(compatibility + compatibility, sender);
        CustomHandler custom = (target, e) =>
        {
            Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args) && Flag(args));
            calls++;
        };
        var combined = custom + custom;
        Core(args, combined, sender);
        Require(calls == SixCalls && args.Seen.Count == TwoCalls);
        Require(ReferenceEquals(args.Seen[1], combined) && !Flag(args));
        Action noArguments = static () => throw new InvalidOperationException("The signature must fail before dispatch.");
        Action<object, string> incompatiblePayload = static (_, _) => throw new InvalidOperationException("The payload must fail before dispatch.");
        _ = Throws<TargetParameterCountException>(() => Core(args, noArguments, sender));
        _ = Throws<ArgumentException>(() => Core(args, incompatiblePayload, sender));
        Require(!Flag(args));
        Core(args, direct, sender);
        Require(calls == SevenCalls && !Flag(args));
    }

    /// <summary>Checks typed input adapters and a content-element route after the snapshot exercise.</summary>
    /// <param name="child">The input route element.</param>
    /// <param name="ev">The event identifier for the content route.</param>
    [SuppressMessage("Maintainability", "CA1508", Justification = "Event callbacks update captured counters; dataflow analysis does not track callback writes.")]
    private static void VerifyLiveInputsAndContent(Element child, RoutedEvent ev)
    {
        var inputCalls = 0;
        child.KeyDown += (_, e) =>
        {
            Require(e.Key == Key.A);
            inputCalls++;
        };
        child.TextInput += (_, e) =>
        {
            Require(e.Text == ValueText);
            inputCalls++;
        };
        child.MouseWheel += (_, e) =>
        {
            Require(e.Delta == WheelDelta);
            inputCalls++;
        };
        child.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent });
        child.RaiseEvent(new TextCompositionEventArgs(ValueText) { RoutedEvent = UIElement.TextInputEvent });
        child.RaiseEvent(new MouseWheelEventArgs(WheelDelta) { RoutedEvent = UIElement.MouseWheelEvent });
        Require(inputCalls == ThreeCalls);
        var content = new ContentElement();
        var contentCalls = 0;
        content.AddHandler(ev, new RoutedEventHandler((sender, _) =>
        {
            Require(ReferenceEquals(sender, content));
            contentCalls++;
        }));
        content.RaiseEvent(new(ev));
        Require(contentCalls == 1);
    }

    /// <summary>Creates a synthetic event identifier without a registered delegate type.</summary>
    /// <returns>The synthetic event identifier.</returns>
    private static RoutedEvent Event() => new("DispatchV3152");

    /// <summary>Reads the canonical Boolean invocation flag.</summary>
    /// <param name="args">The routed event data.</param>
    /// <returns>Whether a canonical invocation is active.</returns>
    private static bool Flag(RoutedEventArgs args) => (bool)_invocationFlag.GetValue(args)!;

    /// <summary>Constructs handler information through its canonical internal constructor.</summary>
    /// <param name="handler">The retained delegate, including null.</param>
    /// <param name="handledToo">The handled-event preference.</param>
    /// <returns>The handler-information value.</returns>
    private static RoutedEventHandlerInfo Info(Delegate? handler, bool handledToo) => (RoutedEventHandlerInfo)_infoConstructor.Invoke([handler, handledToo]);

    /// <summary>Invokes the canonical handler-information dispatch method.</summary>
    /// <param name="info">The handler-information value.</param>
    /// <param name="target">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private static void Invoke(RoutedEventHandlerInfo info, object? target, RoutedEventArgs args) => Reflect(_infoMethod, info, [target, args]);

    /// <summary>Invokes the canonical two-argument event-data bridge.</summary>
    /// <param name="args">The routed event data.</param>
    /// <param name="handler">The original delegate.</param>
    /// <param name="target">The event sender.</param>
    private static void Core(RoutedEventArgs args, Delegate handler, object? target) => Reflect(_coreMethod, args, [handler, target]);

    /// <summary>Invokes the existing registration-adapter bridge.</summary>
    /// <param name="args">The routed event data.</param>
    /// <param name="handler">The original delegate.</param>
    /// <param name="target">The event sender.</param>
    /// <param name="adapter">The registration adapter.</param>
    private static void Adapt(RoutedEventArgs args, Delegate handler, object? target, EventHandler<RoutedEventArgs> adapter) => Reflect(_adapterMethod, args, [handler, target, adapter]);

    /// <summary>Removes exactly the test reflection envelope while preserving product exceptions.</summary>
    /// <param name="method">The internal method.</param>
    /// <param name="receiver">The instance receiving the invocation.</param>
    /// <param name="parameters">The original arguments.</param>
    private static void Reflect(MethodInfo method, object receiver, object?[] parameters)
    {
        try
        {
            _ = method.Invoke(receiver, parameters);
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
        }
    }

    /// <summary>Checks exact method declaration metadata and oblivious reference nullability.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="attributes">The required method attributes.</param>
    /// <param name="returnType">The required return type.</param>
    /// <param name="names">The required parameter names.</param>
    /// <param name="parameterTypes">The required parameter types.</param>
    private static void CheckMethod(MethodInfo method, MethodAttributes attributes, Type returnType, string[] names, Type[] parameterTypes)
    {
        Require(method.Attributes == attributes && method.ReturnType == returnType && !method.IsGenericMethod);
        var parameters = method.GetParameters();
        CheckParameterNames(parameters, names);
        Require(parameters.Length == parameterTypes.Length);
        Require(method.GetCustomAttributesData().Count == 0 && method.ReturnParameter.GetCustomAttributesData().Count == 0);
        var context = new NullabilityInfoContext();
        Require(returnType.IsValueType || context.Create(method.ReturnParameter).ReadState == NullabilityState.Unknown);
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].ParameterType == parameterTypes[index]);
            CheckParameterMetadata(parameters[index]);
        }
    }

    /// <summary>Checks parameter names without array LINQ allocation.</summary>
    /// <param name="parameters">The observed parameters.</param>
    /// <param name="names">The required parameter names.</param>
    private static void CheckParameterNames(ParameterInfo[] parameters, string[] names)
    {
        Require(parameters.Length == names.Length);
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].Name == names[index]);
        }
    }

    /// <summary>Checks parameter attributes and oblivious reference nullability.</summary>
    /// <param name="parameter">The parameter to inspect.</param>
    private static void CheckParameterMetadata(ParameterInfo parameter)
    {
        Require(parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributesData().Count == 0);
        var context = new NullabilityInfoContext();
        Require(parameter.ParameterType.IsValueType || context.Create(parameter).ReadState == NullabilityState.Unknown);
    }

    /// <summary>Returns the expected exception from an action.</summary>
    /// <typeparam name="T">The required exception type.</typeparam>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The observed exception.</returns>
    private static T Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T failure)
        {
            return failure;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    /// <summary>Checks that an action throws the same callback exception instance.</summary>
    /// <param name="action">The operation expected to fail.</param>
    /// <param name="expected">The original callback exception.</param>
    private static void SameFailure(Action action, Exception expected)
    {
        try
        {
            action();
        }
        catch (Exception actual)
        {
            Require(ReferenceEquals(actual, expected));
            return;
        }

        throw new InvalidOperationException("Expected callback failure.");
    }

    /// <summary>Checks a trace against its expected sequence.</summary>
    /// <typeparam name="T">The trace element type.</typeparam>
    /// <param name="actual">The observed trace.</param>
    /// <param name="expected">The required trace.</param>
    private static void Equal<T>(IEnumerable<T> actual, IEnumerable<T> expected) => Require(actual.SequenceEqual(expected));

    /// <summary>Throws when a dispatch contract assertion fails.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Dispatch contract failed.");
    }

    /// <summary>Provides distinct target and method identities for delegate equality.</summary>
    private sealed class Receiver
    {
        /// <summary>Consumes event data using the first method identity.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event data.</param>
        public void One(object sender, RoutedEventArgs args) => GC.KeepAlive((this, sender, args));

        /// <summary>Consumes event data using the second method identity.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event data.</param>
        [SuppressMessage("Style", "SST2318", Justification = "A distinct method identity is required to test delegate method inequality.")]
        public void Two(object sender, RoutedEventArgs args) => GC.KeepAlive((this, sender, args));
    }

    /// <summary>Exposes visual parenting for live route tests.</summary>
    private sealed class Element : UIElement
    {
        /// <summary>Attaches a child to the visual route.</summary>
        /// <param name="child">The visual child.</param>
        public void Add(UIElement child) => AddVisualChild(child);
    }

    /// <summary>Observes original delegates and supports override replacement and reentry.</summary>
    private sealed class DispatchArgs : RoutedEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="DispatchArgs"/> class.</summary>
        /// <param name="ev">The event identifier, including null for permissive adapter tests.</param>
        public DispatchArgs(RoutedEvent? ev)
            : base(ev)
        {
        }

        /// <summary>Gets the original delegate values received by the override.</summary>
        public List<Delegate> Seen { get; } = [];

        /// <summary>Gets or sets a value indicating whether the override skips base dispatch.</summary>
        public bool SkipBase { get; set; }

        /// <summary>Gets or sets the replacement delegate supplied to the base hook.</summary>
        public Delegate? Replacement { get; set; }

        /// <summary>Gets or sets the observation invoked before optional base dispatch.</summary>
        public Action<Delegate, object?>? BeforeBase { get; set; }

        /// <summary>Calls canonical base dispatch without passing through the observation override.</summary>
        /// <param name="handler">The original delegate.</param>
        /// <param name="target">The event sender.</param>
        public void CallBase(Delegate handler, object? target) => base.InvokeEventHandler(handler, target);

        /// <inheritdoc/>
        protected override void InvokeEventHandler(Delegate genericHandler, object? genericTarget)
        {
            Seen.Add(genericHandler);
            BeforeBase?.Invoke(genericHandler, genericTarget);
            if (SkipBase)
            {
                return;
            }

            base.InvokeEventHandler(Replacement ?? genericHandler, genericTarget);
        }
    }
}
