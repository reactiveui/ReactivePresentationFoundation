// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete passive GiveFeedback payload and handler contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Delegate callbacks assign state that the analyzer cannot follow.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1000", Justification = "Focused callback and reflection assertions favor direct contract expressions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as direct assertions and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The assertion and callback checks intentionally keep their exceptional paths local.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Metadata arities, flag counts, and multicast positions are canonical contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated assertion suffixes keep each metadata failure self-contained.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1521", Justification = "Single-row metadata assertions preserve the reviewed contract inventory.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test members are described by their surrounding assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1611", Justification = "Private focused-test helper parameters are self-describing.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1615", Justification = "The private exception-capture helper has an evident return contract.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2221", Justification = "Delegate calls are performed for their observable callback effects.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2228", Justification = "Delegate locals make multicast composition and identity explicit.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Concatenation keeps assertion labels allocation-free when the assertion succeeds.")]
public sealed class GiveFeedbackEventArgsTests
{
    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly ConstructorInfo s_constructor = typeof(GiveFeedbackEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(DragDropEffects), typeof(bool)],
        null)!;

    private static readonly MethodInfo s_dispatch = typeof(GiveFeedbackEventArgs).GetMethod(
        "InvokeEventHandler",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;

    private static readonly NullabilityInfoContext s_nullability = new();

    /// <summary>All allowed flag combinations and both cursor states round-trip, and cursor choice stays mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndPropertiesPreserveEveryAllowedCombination()
    {
        var effects = Enumerable.Range(0, 8)
            .Select(value => (DragDropEffects)value)
            .Concat(Enumerable.Range(0, 8).Select(value => DragDropEffects.Scroll | (DragDropEffects)value));

        foreach (var effect in effects)
        {
            foreach (var initialCursorChoice in new[] { false, true })
            {
                var args = Create(effect, initialCursorChoice);
                await Assert.That(args.Effects == effect).IsTrue().Because("The constructor must preserve every allowed effect combination.");
                await Assert.That(args.UseDefaultCursors == initialCursorChoice).IsTrue().Because("The constructor must preserve the cursor choice.");
                args.UseDefaultCursors = !initialCursorChoice;
                await Assert.That(args.UseDefaultCursors == !initialCursorChoice).IsTrue().Because("The cursor choice must remain mutable.");
                args.UseDefaultCursors = initialCursorChoice;
                await Assert.That(args.UseDefaultCursors == initialCursorChoice).IsTrue().Because("The cursor choice must round-trip in both directions.");
            }
        }
    }

    /// <summary>Undefined effects trigger genuine Debug diagnostics and retain their values in Release.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedEffectsFollowConfigurationValidationBehavior()
    {
        DragDropEffects[] effects =
        [
            (DragDropEffects)8,
            DragDropEffects.Scroll | (DragDropEffects)8,
            (DragDropEffects)int.MaxValue,
            (DragDropEffects)(-1),
        ];

        foreach (var effect in effects)
        {
            await DragEventUndefinedFlagsDebug.VerifyAsync("give-feedback", (int)effect, false);
        }
    }

    /// <summary>The protected override preserves typed dispatch, multicast order and genuine failure behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedDispatchPreservesCanonicalBehavior()
    {
        var sender = new object();
        var args = Create(DragDropEffects.Move, true);
        object? observedSender = null;
        GiveFeedbackEventArgs? observedArgs = null;
        var order = new List<int>();
        GiveFeedbackEventHandler first = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            observedArgs = eventArgs;
            eventArgs.UseDefaultCursors = false;
            order.Add(1);
        };
        GiveFeedbackEventHandler second = (_, eventArgs) =>
        {
            if (!eventArgs.UseDefaultCursors)
            {
                order.Add(2);
            }
        };

        s_dispatch.Invoke(args, [first + second, sender]);
        await Assert.That(ReferenceEquals(observedSender, sender)).IsTrue().Because("Typed dispatch must preserve sender identity.");
        await Assert.That(ReferenceEquals(observedArgs, args)).IsTrue().Because("Typed dispatch must preserve payload identity.");
        await Assert.That(!args.UseDefaultCursors).IsTrue().Because("A handler mutation must be visible to later handlers and the caller.");
        await Assert.That(order.SequenceEqual([1, 2])).IsTrue().Because("Typed dispatch must preserve multicast order.");

        observedSender = sender;
        var nullSenderPayloadPreserved = false;
        GiveFeedbackEventHandler nullSenderHandler = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            nullSenderPayloadPreserved = ReferenceEquals(eventArgs, args);
        };
        s_dispatch.Invoke(args, [nullSenderHandler, null!]);
        await Assert.That(nullSenderPayloadPreserved).IsTrue();
        await Assert.That(observedSender is null).IsTrue().Because("A null sender must pass through unchanged.");

        var failure = new InvalidOperationException("handler failure");
        GiveFeedbackEventHandler throwingHandler = (_, _) => throw failure;
        await Assert.That(ReferenceEquals(CaptureDispatchFailure(args, throwingHandler, sender), failure)).IsTrue().Because("Handler exceptions must propagate by identity.");
        await Assert.That(CaptureDispatchFailure(args, new RoutedEventHandler((_, _) => { }), sender) is InvalidCastException).IsTrue().Because("A wrong delegate type must fail at the typed cast.");
        await Assert.That(CaptureDispatchFailure(args, null!, sender) is NullReferenceException).IsTrue().Because("A null handler must fail when invoked.");

        GiveFeedbackEventHandler acceptsNulls = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            observedArgs = eventArgs;
        };
        acceptsNulls(null!, null!);
        await Assert.That(observedSender is null && observedArgs is null).IsTrue().Because("Direct delegate invocation must preserve nullable-oblivious null values.");
    }

    /// <summary>The event-data type has the exact declared shape of the pinned runtime source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check keeps the related event-data metadata in one reviewable unit.")]
    public async Task EventArgsMetadataMatchesPinnedRuntimeShape()
    {
        var type = typeof(GiveFeedbackEventArgs);
        await Assert.That(type.Assembly.GetName().Name == "PresentationCore").IsTrue().Because("The physical owner must be PresentationCore.");
        await Assert.That(type.FullName == "System.Windows.GiveFeedbackEventArgs").IsTrue().Because("The full name must match.");
        await Assert.That(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit)).IsTrue().Because("The type flags must match.");
        await Assert.That(type.BaseType == typeof(RoutedEventArgs)).IsTrue().Because("The direct base type must match.");
        await Assert.That(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(RoutedEventArgs).GetInterfaces().Select(value => value.FullName))).IsTrue().Because("The payload must not add interfaces.");

        var constructors = type.GetConstructors(DeclaredMembers);
        await Assert.That(constructors.Length == 1 && constructors[0] == s_constructor).IsTrue().Because("Exactly one declared internal constructor is required.");
        await Assert.That(s_constructor.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName)).IsTrue().Because("Constructor flags must match.");
        await VerifyParameters(s_constructor, [typeof(DragDropEffects), typeof(bool)], ["effects", "useDefaultCursors"]);

        var effects = type.GetProperty(nameof(GiveFeedbackEventArgs.Effects), DeclaredMembers)!;
        await Assert.That(effects.Attributes == PropertyAttributes.None && effects.PropertyType == typeof(DragDropEffects)).IsTrue().Because("Effects property metadata must match.");
        await Assert.That(effects.GetIndexParameters().Length == 0 && effects.SetMethod is null).IsTrue().Because("Effects must be a non-indexed getter-only property.");
        await VerifyAccessor(effects.GetMethod!, typeof(DragDropEffects), []);

        var cursors = type.GetProperty(nameof(GiveFeedbackEventArgs.UseDefaultCursors), DeclaredMembers)!;
        await Assert.That(cursors.Attributes == PropertyAttributes.None && cursors.PropertyType == typeof(bool)).IsTrue().Because("UseDefaultCursors property metadata must match.");
        await Assert.That(cursors.GetIndexParameters().Length == 0).IsTrue().Because("UseDefaultCursors must not be indexed.");
        await VerifyAccessor(cursors.GetMethod!, typeof(bool), []);
        await VerifyAccessor(cursors.SetMethod!, typeof(void), [typeof(bool)]);
        await Assert.That(cursors.SetMethod!.GetParameters()[0].Name == "value").IsTrue().Because("The setter parameter name must match.");

        await Assert.That(s_dispatch.Attributes == (MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig)).IsTrue().Because("The dispatch override flags must match.");
        await Assert.That(s_dispatch.ReturnType == typeof(void)).IsTrue().Because("The dispatch override must return void.");
        await Assert.That(s_dispatch.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs)).IsTrue().Because("The dispatch method must override RoutedEventArgs.");
        await VerifyParameters(s_dispatch, [typeof(Delegate), typeof(object)], ["genericHandler", "genericTarget"]);
        foreach (var parameter in s_dispatch.GetParameters())
        {
            await Assert.That(s_nullability.Create(parameter).ReadState == NullabilityState.Unknown).IsTrue().Because("Dispatch reference parameters must remain nullable-oblivious.");
        }

        var fields = type.GetFields(DeclaredMembers);
        await Assert.That(fields.Length == 2).IsTrue().Because("The runtime type must contain exactly the two genuine instance fields.");
        await VerifyMutablePrivateField(type.GetField("_effects", DeclaredMembers)!, typeof(DragDropEffects));
        await VerifyMutablePrivateField(type.GetField("_useDefaultCursors", DeclaredMembers)!, typeof(bool));

        await Assert.That(type.GetProperties(DeclaredMembers).Length == 2).IsTrue().Because("Only the two canonical properties may be declared.");
        await Assert.That(type.GetMethods(DeclaredMembers).Length == 4).IsTrue().Because("Only the three accessors and dispatch override may be declared.");
        await Assert.That(type.TypeInitializer is null).IsTrue().Because("No static constructor may be introduced.");
        await Assert.That(type.GetEvents(DeclaredMembers).Length == 0).IsTrue().Because("No events may be introduced.");
        await Assert.That(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0).IsTrue().Because("No nested types may be introduced.");
    }

    /// <summary>The delegate retains all four pinned metadata rows and nullable-oblivious signatures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check keeps the complete generated delegate surface in one reviewable unit.")]
    public async Task DelegateMetadataMatchesPinnedContract()
    {
        var eventArgsType = typeof(GiveFeedbackEventArgs);
        var type = typeof(GiveFeedbackEventHandler);
        await Assert.That(type.Assembly == eventArgsType.Assembly).IsTrue().Because("The delegate must share the payload's PresentationCore owner.");
        await Assert.That(type.FullName == "System.Windows.GiveFeedbackEventHandler").IsTrue().Because("The delegate full name must match.");
        await Assert.That(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed)).IsTrue().Because("The delegate type flags must match.");
        await Assert.That(type.BaseType == typeof(MulticastDelegate)).IsTrue().Because("The delegate base type must match.");
        await Assert.That(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(MulticastDelegate).GetInterfaces().Select(value => value.FullName))).IsTrue().Because("The delegate must not add interfaces.");

        var constructors = type.GetConstructors(DeclaredMembers);
        await Assert.That(constructors.Length == 1).IsTrue().Because("The delegate must expose one runtime constructor.");
        var constructor = constructors[0];
        await Assert.That(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName)).IsTrue().Because("Delegate constructor flags must match.");
        await Assert.That(constructor.MethodImplementationFlags == MethodImplAttributes.Runtime && constructor.GetMethodBody() is null).IsTrue().Because("The delegate constructor must be runtime implemented.");
        await VerifyParameters(constructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        await VerifyReferenceParameterOblivious(constructor.GetParameters()[0], "delegate constructor target");

        var methods = type.GetMethods(DeclaredMembers);
        await Assert.That(methods.Length == 3).IsTrue().Because("The delegate must declare Invoke, BeginInvoke and EndInvoke.");
        var invoke = type.GetMethod("Invoke", DeclaredMembers)!;
        var beginInvoke = type.GetMethod("BeginInvoke", DeclaredMembers)!;
        var endInvoke = type.GetMethod("EndInvoke", DeclaredMembers)!;
        await VerifyDelegateMethod(invoke, typeof(void), [typeof(object), eventArgsType], ["sender", "e"]);
        await VerifyDelegateMethod(beginInvoke, typeof(IAsyncResult), [typeof(object), eventArgsType, typeof(AsyncCallback), typeof(object)], ["sender", "e", "callback", "object"]);
        await VerifyDelegateMethod(endInvoke, typeof(void), [typeof(IAsyncResult)], ["result"]);

        foreach (var method in methods)
        {
            foreach (var parameter in method.GetParameters().Where(parameter => !parameter.ParameterType.IsValueType))
            {
                await VerifyReferenceParameterOblivious(parameter, method.Name + " parameter");
            }
        }

        await Assert.That(s_nullability.Create(beginInvoke.ReturnParameter).ReadState == NullabilityState.Unknown).IsTrue().Because("BeginInvoke return metadata must remain nullable-oblivious.");
        await Assert.That(type.GetFields(DeclaredMembers).Length == 0 && type.GetProperties(DeclaredMembers).Length == 0 && type.GetEvents(DeclaredMembers).Length == 0).IsTrue().Because("The delegate must not declare fields, properties or events.");
        await Assert.That(type.TypeInitializer is null).IsTrue().Because("The delegate must not declare a static constructor.");
        await Assert.That(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0).IsTrue().Because("The delegate must not declare nested types.");
    }

    private static GiveFeedbackEventArgs Create(DragDropEffects effects, bool useDefaultCursors) =>
        (GiveFeedbackEventArgs)s_constructor.Invoke([effects, useDefaultCursors]);

    /// <summary>Invokes the protected hook and unwraps reflection's transport exception.</summary>
    private static Exception? CaptureDispatchFailure(GiveFeedbackEventArgs args, Delegate handler, object target)
    {
        try
        {
            s_dispatch.Invoke(args, [handler, target]);
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException;
        }
    }

    /// <summary>Checks a canonical explicit property accessor.</summary>
    private static async Task VerifyAccessor(MethodInfo method, Type returnType, Type[] parameterTypes)
    {
        await Assert.That(method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName)).IsTrue().Because(method.Name + " flags must match.");
        await Assert.That(method.ReturnType == returnType).IsTrue().Because(method.Name + " return type must match.");
        await Assert.That(!method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)).IsTrue().Because(method.Name + " must remain an explicit accessor.");
        await Assert.That(method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(parameterTypes)).IsTrue().Because(method.Name + " parameter types must match.");
    }

    /// <summary>Checks a runtime-provided delegate method.</summary>
    private static async Task VerifyDelegateMethod(MethodInfo method, Type returnType, Type[] parameterTypes, string[] parameterNames)
    {
        await Assert.That(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot)).IsTrue().Because(method.Name + " flags must match.");
        await Assert.That(method.MethodImplementationFlags == MethodImplAttributes.Runtime && method.GetMethodBody() is null).IsTrue().Because(method.Name + " must be runtime implemented.");
        await Assert.That(method.ReturnType == returnType).IsTrue().Because(method.Name + " return type must match.");
        await VerifyParameters(method, parameterTypes, parameterNames);
    }

    /// <summary>Checks exact parameter types, names and flags.</summary>
    private static async Task VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        await Assert.That(parameters.Length == types.Length && parameters.Length == names.Length).IsTrue().Because(method.Name + " parameter arity must match.");
        for (var index = 0; index < parameters.Length; index++)
        {
            await Assert.That(parameters[index].ParameterType == types[index]).IsTrue().Because(method.Name + " parameter type must match.");
            await Assert.That(parameters[index].Name == names[index]).IsTrue().Because(method.Name + " parameter name must match.");
            await Assert.That(parameters[index].Attributes == ParameterAttributes.None).IsTrue().Because(method.Name + " parameter flags must remain empty.");
        }
    }

    /// <summary>Checks a genuine mutable private backing field.</summary>
    private static async Task VerifyMutablePrivateField(FieldInfo field, Type fieldType)
    {
        await Assert.That(field.Attributes == FieldAttributes.Private).IsTrue().Because(field.Name + " flags must match.");
        await Assert.That(field.FieldType == fieldType).IsTrue().Because(field.Name + " type must match.");
        await Assert.That(!field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)).IsTrue().Because(field.Name + " must remain explicit storage.");
    }

    /// <summary>Checks that a reference parameter remains nullable-oblivious.</summary>
    private static async Task VerifyReferenceParameterOblivious(ParameterInfo parameter, string label) =>
        await Assert.That(s_nullability.Create(parameter).ReadState == NullabilityState.Unknown).IsTrue().Because(label + " must remain nullable-oblivious.");
}
