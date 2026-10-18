// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace RibbonKeyTipAccessedCarrierParityV3755;

/// <summary>Tests the KeyTipAccessed event-data and delegate contracts.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Delegate callbacks assign state that the analyzer cannot follow.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1000", Justification = "Focused callback and reflection assertions favor direct contract expressions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as direct assertions and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The assertion helper intentionally nests its exceptional path.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1201", Justification = "The shared reflection flags remain adjacent to the reflection helpers.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Metadata arities and fixed multicast positions are canonical contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1521", Justification = "Single-row metadata assertions preserve the reviewed contract inventory.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test helpers are described by their surrounding assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1611", Justification = "Private focused-test helper parameters are self-describing.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1615", Justification = "The private exception-capture helper has an evident return contract.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2202", Justification = "Explicit exception construction makes identity verification unambiguous.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Concatenation keeps assertion labels allocation-free when the assertion succeeds.")]
public sealed class Contracts
{
    private static readonly NullabilityInfoContext s_nullability = new();

    /// <summary>Construction and mutation preserve independent references, including null.</summary>
    [Test]
    public void ConstructionAndMutationPreserveReferences()
    {
        var firstValue = new KeyTipAccessedEventArgs();
        var secondValue = new KeyTipAccessedEventArgs();
        Require(firstValue.TargetKeyTipScope is null, "The initial target scope must be null.");
        Require(firstValue.RoutedEvent is null, "Construction must not manufacture a routed-event owner.");

        var first = new DependencyObject();
        var second = new DependencyObject();
        firstValue.TargetKeyTipScope = first;
        secondValue.TargetKeyTipScope = second;
        Require(ReferenceEquals(firstValue.TargetKeyTipScope, first), "The first target must be retained by identity.");
        Require(ReferenceEquals(secondValue.TargetKeyTipScope, second), "Separate instances must own separate target slots.");

        firstValue.TargetKeyTipScope = second;
        Require(ReferenceEquals(firstValue.TargetKeyTipScope, second), "A replacement target must be retained by identity.");
        firstValue.TargetKeyTipScope = null!;
        Require(firstValue.TargetKeyTipScope is null, "The target scope must accept null.");
        Require(ReferenceEquals(secondValue.TargetKeyTipScope, second), "Mutating one instance must not affect another.");
    }

    /// <summary>The protected hook preserves sender, payload, multicast order and genuine failures.</summary>
    [Test]
    public void TypedDispatchPreservesCanonicalBehavior()
    {
        var value = new DispatchProbe();
        var sender = new object();
        var order = new List<int>();
        object? observedSender = null;
        KeyTipAccessedEventArgs? observedEventArgs = null;
        KeyTipAccessedEventHandler first = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            observedEventArgs = eventArgs;
            order.Add(1);
        };
        KeyTipAccessedEventHandler second = (_, _) => order.Add(2);
        KeyTipAccessedEventHandler combined = (first + second)!;
        value.Dispatch(combined, sender);
        Require(ReferenceEquals(observedSender, sender), "Typed dispatch must preserve sender identity.");
        Require(ReferenceEquals(observedEventArgs, value), "Typed dispatch must preserve payload identity.");
        Require(order.SequenceEqual([1, 2]), "Typed dispatch must retain multicast order.");

        observedSender = new object();
        KeyTipAccessedEventHandler nullSenderHandler = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            Require(ReferenceEquals(eventArgs, value), "Null-sender dispatch must preserve the payload.");
        };
        value.Dispatch(nullSenderHandler, null!);
        Require(observedSender is null, "A null sender must pass through unchanged.");

        var failure = new InvalidOperationException("handler failure");
        Exception? caught = null;
        KeyTipAccessedEventHandler throwingHandler = (_, _) => throw failure;
        try
        {
            value.Dispatch(throwingHandler, sender);
        }
        catch (InvalidOperationException exception)
        {
            caught = exception;
        }

        Require(ReferenceEquals(caught, failure), "Handler exceptions must propagate by identity.");
        Require(Capture(() => value.Dispatch(new RoutedEventHandler((_, _) => { }), sender)) is InvalidCastException, "A wrong delegate type must fail at the typed cast.");
        Require(Capture(() => value.Dispatch(null!, sender)) is NullReferenceException, "A null handler must fail when invoked.");
    }

    /// <summary>The class has the exact declared runtime shape produced by the pinned WPF source.</summary>
    [Test]
    public void EventArgsMetadataMatchesPinnedRuntimeShape()
    {
        var type = typeof(KeyTipAccessedEventArgs);
        Require(type.Assembly.GetName().Name == "System.Windows.Controls.Ribbon", "The physical owner must be System.Windows.Controls.Ribbon.");
        Require(type.FullName == "System.Windows.Controls.KeyTipAccessedEventArgs", "The event-data full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit), "The event-data type flags must match.");
        Require(type.BaseType == typeof(RoutedEventArgs), "The event-data base type must match.");
        Require(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(RoutedEventArgs).GetInterfaces().Select(value => value.FullName)), "The event-data type must not add interfaces.");
        VerifyNoAttributes(type, "event-data type");

        var constructors = type.GetConstructors(DeclaredInstances);
        Require(constructors.Length == 1, "Exactly one declared constructor is required.");
        var constructor = constructors[0];
        Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Constructor flags must match.");
        Require(constructor.GetParameters().Length == 0, "The constructor must be parameterless.");
        VerifyNoAttributes(constructor, "constructor");

        var property = type.GetProperty(nameof(KeyTipAccessedEventArgs.TargetKeyTipScope), DeclaredInstances)!;
        Require(property.Attributes == PropertyAttributes.None && property.PropertyType == typeof(DependencyObject), "TargetKeyTipScope property metadata must match.");
        Require(property.GetIndexParameters().Length == 0, "TargetKeyTipScope must not be indexed.");
        VerifyNoAttributes(property, "TargetKeyTipScope property");
        Require(s_nullability.Create(property).ReadState == NullabilityState.Unknown && s_nullability.Create(property).WriteState == NullabilityState.Unknown, "TargetKeyTipScope must remain nullable-oblivious.");

        var getter = property.GetMethod!;
        var setter = property.SetMethod!;
        VerifyAccessor(getter, typeof(DependencyObject), []);
        VerifyAccessor(setter, typeof(void), [typeof(DependencyObject)]);
        VerifyReferenceParameterOblivious(setter.GetParameters()[0], "TargetKeyTipScope setter value");
        Require(s_nullability.Create(getter.ReturnParameter).ReadState == NullabilityState.Unknown, "The property getter return must remain nullable-oblivious.");

        var hook = type.GetMethod("InvokeEventHandler", DeclaredInstances)!;
        Require(hook.Attributes == (MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig), "The dispatch hook flags must match.");
        Require(hook.ReturnType == typeof(void), "The dispatch hook must return void.");
        VerifyNoAttributes(hook, "dispatch hook");
        VerifyNoAttributes(hook.ReturnParameter, "dispatch-hook return");
        VerifyParameters(hook, [typeof(Delegate), typeof(object)], ["genericHandler", "genericTarget"]);
        foreach (var parameter in hook.GetParameters())
        {
            VerifyReferenceParameterOblivious(parameter, "dispatch-hook parameter");
        }

        var fields = type.GetFields(DeclaredInstances);
        Require(fields.Length == 1, "The event-data runtime type must contain one declared instance field.");
        var field = fields[0];
        Require(field.Name == "<TargetKeyTipScope>k__BackingField", "The genuine auto-property backing-field name must be preserved.");
        Require(field.FieldType == typeof(DependencyObject) && field.Attributes == FieldAttributes.Private, "The genuine backing-field type and flags must be preserved.");
        VerifyOnlyCompilerGenerated(field, "TargetKeyTipScope backing field");
        Require(s_nullability.Create(field).ReadState == NullabilityState.Unknown, "The backing field must remain nullable-oblivious.");

        Require(type.GetProperties(DeclaredInstances).Length == 1, "Only the canonical property may be declared.");
        Require(type.GetMethods(DeclaredInstances).Length == 3, "Only the accessors and dispatch hook may be declared.");
        Require(type.GetEvents(DeclaredInstances).Length == 0 && type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "No events or nested types may be introduced.");
    }

    /// <summary>The delegate retains all four pinned metadata rows and nullable-oblivious signatures.</summary>
    [Test]
    public void DelegateMetadataMatchesPinnedContract()
    {
        var eventArgsType = typeof(KeyTipAccessedEventArgs);
        var type = typeof(KeyTipAccessedEventHandler);
        Require(type.Assembly == eventArgsType.Assembly, "The delegate must share the event-data owner.");
        Require(type.FullName == "System.Windows.Controls.KeyTipAccessedEventHandler", "The delegate full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "The delegate type flags must match.");
        Require(type.BaseType == typeof(MulticastDelegate), "The delegate base type must match.");
        Require(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(MulticastDelegate).GetInterfaces().Select(value => value.FullName)), "The delegate inherited interfaces must match MulticastDelegate.");
        VerifyNoAttributes(type, "delegate type");

        var constructors = type.GetConstructors(DeclaredInstances);
        Require(constructors.Length == 1, "The delegate must expose one runtime constructor.");
        var constructor = constructors[0];
        Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Delegate constructor flags must match.");
        Require(constructor.MethodImplementationFlags == MethodImplAttributes.Runtime, "The delegate constructor must retain runtime implementation flags.");
        VerifyNoAttributes(constructor, "delegate constructor");
        VerifyParameters(constructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        VerifyReferenceParameterOblivious(constructor.GetParameters()[0], "delegate constructor target");

        var methods = type.GetMethods(DeclaredInstances);
        Require(methods.Length == 3, "The delegate must declare Invoke, BeginInvoke and EndInvoke.");
        var invoke = type.GetMethod("Invoke", DeclaredInstances)!;
        var beginInvoke = type.GetMethod("BeginInvoke", DeclaredInstances)!;
        var endInvoke = type.GetMethod("EndInvoke", DeclaredInstances)!;
        VerifyDelegateMethod(invoke, typeof(void), [typeof(object), eventArgsType], ["sender", "e"]);
        VerifyDelegateMethod(beginInvoke, typeof(IAsyncResult), [typeof(object), eventArgsType, typeof(AsyncCallback), typeof(object)], ["sender", "e", "callback", "object"]);
        VerifyDelegateMethod(endInvoke, typeof(void), [typeof(IAsyncResult)], ["result"]);

        foreach (var method in methods)
        {
            foreach (var parameter in method.GetParameters().Where(parameter => !parameter.ParameterType.IsValueType))
            {
                VerifyReferenceParameterOblivious(parameter, method.Name + " parameter");
            }
        }

        Require(s_nullability.Create(beginInvoke.ReturnParameter).ReadState == NullabilityState.Unknown, "BeginInvoke return metadata must remain nullable-oblivious.");
        Require(type.GetFields(DeclaredInstances).Length == 0 && type.GetProperties(DeclaredInstances).Length == 0 && type.GetEvents(DeclaredInstances).Length == 0, "The delegate must not declare fields, properties or events.");
    }

    private const BindingFlags DeclaredInstances = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Checks an auto-property accessor.</summary>
    private static void VerifyAccessor(MethodInfo method, Type returnType, Type[] parameterTypes)
    {
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "Accessor flags must match.");
        Require(method.ReturnType == returnType, "Accessor return type must match.");
        VerifyOnlyCompilerGenerated(method, method.Name);
        VerifyNoAttributes(method.ReturnParameter, method.Name + " return");
        VerifyParameters(method, parameterTypes, method.Name.StartsWith("set_", StringComparison.Ordinal) ? ["value"] : []);
    }

    /// <summary>Checks a runtime-provided delegate method.</summary>
    private static void VerifyDelegateMethod(MethodInfo method, Type returnType, Type[] parameterTypes, string[] parameterNames)
    {
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot), method.Name + " flags must match.");
        Require(method.MethodImplementationFlags == MethodImplAttributes.Runtime, method.Name + " implementation flags must match.");
        Require(method.ReturnType == returnType, method.Name + " return type must match.");
        VerifyNoAttributes(method, method.Name);
        VerifyNoAttributes(method.ReturnParameter, method.Name + " return");
        VerifyParameters(method, parameterTypes, parameterNames);
    }

    /// <summary>Checks exact parameter types, names, flags and attributes.</summary>
    private static void VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        Require(parameters.Length == types.Length && parameters.Length == names.Length, method.Name + " parameter arity must match.");
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].ParameterType == types[index], method.Name + " parameter type must match.");
            Require(parameters[index].Name == names[index], method.Name + " parameter name must match.");
            Require(parameters[index].Attributes == ParameterAttributes.None, method.Name + " parameter flags must remain empty.");
            VerifyNoAttributes(parameters[index], method.Name + " parameter");
        }
    }

    /// <summary>Checks that a reference parameter has nullable-oblivious metadata.</summary>
    private static void VerifyReferenceParameterOblivious(ParameterInfo parameter, string label) =>
        Require(s_nullability.Create(parameter).ReadState == NullabilityState.Unknown, label + " must remain nullable-oblivious.");

    /// <summary>Checks that metadata carries no custom attributes.</summary>
    private static void VerifyNoAttributes(ICustomAttributeProvider provider, string label)
    {
        var attributes = provider switch
        {
            MemberInfo member => member.GetCustomAttributesData(),
            ParameterInfo parameter => parameter.GetCustomAttributesData(),
            _ => throw new InvalidOperationException("Unsupported metadata provider."),
        };
        Require(attributes.Count == 0, label + " must not acquire custom attributes.");
    }

    /// <summary>Checks the one compiler-generated marker emitted by the genuine auto-property.</summary>
    private static void VerifyOnlyCompilerGenerated(MemberInfo member, string label)
    {
        var attributes = member.GetCustomAttributesData();
        Require(attributes.Count == 1 && attributes[0].AttributeType == typeof(CompilerGeneratedAttribute), label + " must carry only CompilerGeneratedAttribute.");
    }

    /// <summary>Captures a synchronous exception.</summary>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Throws when a contract assertion fails.</summary>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Exposes the protected WPF dispatch hook for focused behavior checks.</summary>
    private sealed class DispatchProbe : KeyTipAccessedEventArgs
    {
        /// <summary>Invokes the protected dispatch hook.</summary>
        /// <param name="handler">The handler to dispatch.</param>
        /// <param name="target">The sender supplied to the handler.</param>
        public void Dispatch(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
