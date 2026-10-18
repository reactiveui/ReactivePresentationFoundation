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
    [Test]
    public void ConstructorAndPropertiesPreserveEveryAllowedCombination()
    {
        var effects = Enumerable.Range(0, 8)
            .Select(value => (DragDropEffects)value)
            .Concat(Enumerable.Range(0, 8).Select(value => DragDropEffects.Scroll | (DragDropEffects)value));

        foreach (var effect in effects)
        {
            foreach (var initialCursorChoice in new[] { false, true })
            {
                var args = Create(effect, initialCursorChoice);
                Require(args.Effects == effect, "The constructor must preserve every allowed effect combination.");
                Require(args.UseDefaultCursors == initialCursorChoice, "The constructor must preserve the cursor choice.");
                args.UseDefaultCursors = !initialCursorChoice;
                Require(args.UseDefaultCursors == !initialCursorChoice, "The cursor choice must remain mutable.");
                args.UseDefaultCursors = initialCursorChoice;
                Require(args.UseDefaultCursors == initialCursorChoice, "The cursor choice must round-trip in both directions.");
            }
        }
    }

    /// <summary>The genuine debug-only mask check does not rewrite or reject values containing undefined bits.</summary>
    [Test]
    public void UndefinedEffectsAreRetainedAfterTheValidationPath()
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
            var args = Create(effect, false);
            Require(args.Effects == effect, "The debug-only mask check must not rewrite or reject an undefined value.");
            Require(!args.UseDefaultCursors, "The independent cursor flag must remain unchanged.");
        }
    }

    /// <summary>The protected override preserves typed dispatch, multicast order and genuine failure behavior.</summary>
    [Test]
    public void TypedDispatchPreservesCanonicalBehavior()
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
        Require(ReferenceEquals(observedSender, sender), "Typed dispatch must preserve sender identity.");
        Require(ReferenceEquals(observedArgs, args), "Typed dispatch must preserve payload identity.");
        Require(!args.UseDefaultCursors, "A handler mutation must be visible to later handlers and the caller.");
        Require(order.SequenceEqual([1, 2]), "Typed dispatch must preserve multicast order.");

        observedSender = sender;
        GiveFeedbackEventHandler nullSenderHandler = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            Require(ReferenceEquals(eventArgs, args), "Null-sender dispatch must preserve the payload.");
        };
        s_dispatch.Invoke(args, [nullSenderHandler, null!]);
        Require(observedSender is null, "A null sender must pass through unchanged.");

        var failure = new InvalidOperationException("handler failure");
        GiveFeedbackEventHandler throwingHandler = (_, _) => throw failure;
        Require(ReferenceEquals(CaptureDispatchFailure(args, throwingHandler, sender), failure), "Handler exceptions must propagate by identity.");
        Require(CaptureDispatchFailure(args, new RoutedEventHandler((_, _) => { }), sender) is InvalidCastException, "A wrong delegate type must fail at the typed cast.");
        Require(CaptureDispatchFailure(args, null!, sender) is NullReferenceException, "A null handler must fail when invoked.");

        GiveFeedbackEventHandler acceptsNulls = (actualSender, eventArgs) =>
        {
            observedSender = actualSender;
            observedArgs = eventArgs;
        };
        acceptsNulls(null!, null!);
        Require(observedSender is null && observedArgs is null, "Direct delegate invocation must preserve nullable-oblivious null values.");
    }

    /// <summary>The event-data type has the exact declared shape of the pinned runtime source.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check keeps the related event-data metadata in one reviewable unit.")]
    public void EventArgsMetadataMatchesPinnedRuntimeShape()
    {
        var type = typeof(GiveFeedbackEventArgs);
        Require(type.Assembly.GetName().Name == "PresentationCore", "The physical owner must be PresentationCore.");
        Require(type.FullName == "System.Windows.GiveFeedbackEventArgs", "The full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit), "The type flags must match.");
        Require(type.BaseType == typeof(RoutedEventArgs), "The direct base type must match.");
        Require(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(RoutedEventArgs).GetInterfaces().Select(value => value.FullName)), "The payload must not add interfaces.");

        var constructors = type.GetConstructors(DeclaredMembers);
        Require(constructors.Length == 1 && constructors[0] == s_constructor, "Exactly one declared internal constructor is required.");
        Require(s_constructor.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Constructor flags must match.");
        VerifyParameters(s_constructor, [typeof(DragDropEffects), typeof(bool)], ["effects", "useDefaultCursors"]);

        var effects = type.GetProperty(nameof(GiveFeedbackEventArgs.Effects), DeclaredMembers)!;
        Require(effects.Attributes == PropertyAttributes.None && effects.PropertyType == typeof(DragDropEffects), "Effects property metadata must match.");
        Require(effects.GetIndexParameters().Length == 0 && effects.SetMethod is null, "Effects must be a non-indexed getter-only property.");
        VerifyAccessor(effects.GetMethod!, typeof(DragDropEffects), []);

        var cursors = type.GetProperty(nameof(GiveFeedbackEventArgs.UseDefaultCursors), DeclaredMembers)!;
        Require(cursors.Attributes == PropertyAttributes.None && cursors.PropertyType == typeof(bool), "UseDefaultCursors property metadata must match.");
        Require(cursors.GetIndexParameters().Length == 0, "UseDefaultCursors must not be indexed.");
        VerifyAccessor(cursors.GetMethod!, typeof(bool), []);
        VerifyAccessor(cursors.SetMethod!, typeof(void), [typeof(bool)]);
        Require(cursors.SetMethod!.GetParameters()[0].Name == "value", "The setter parameter name must match.");

        Require(s_dispatch.Attributes == (MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig), "The dispatch override flags must match.");
        Require(s_dispatch.ReturnType == typeof(void), "The dispatch override must return void.");
        Require(s_dispatch.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "The dispatch method must override RoutedEventArgs.");
        VerifyParameters(s_dispatch, [typeof(Delegate), typeof(object)], ["genericHandler", "genericTarget"]);
        foreach (var parameter in s_dispatch.GetParameters())
        {
            Require(s_nullability.Create(parameter).ReadState == NullabilityState.Unknown, "Dispatch reference parameters must remain nullable-oblivious.");
        }

        var fields = type.GetFields(DeclaredMembers);
        Require(fields.Length == 2, "The runtime type must contain exactly the two genuine instance fields.");
        VerifyMutablePrivateField(type.GetField("_effects", DeclaredMembers)!, typeof(DragDropEffects));
        VerifyMutablePrivateField(type.GetField("_useDefaultCursors", DeclaredMembers)!, typeof(bool));

        Require(type.GetProperties(DeclaredMembers).Length == 2, "Only the two canonical properties may be declared.");
        Require(type.GetMethods(DeclaredMembers).Length == 4, "Only the three accessors and dispatch override may be declared.");
        Require(type.TypeInitializer is null, "No static constructor may be introduced.");
        Require(type.GetEvents(DeclaredMembers).Length == 0, "No events may be introduced.");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "No nested types may be introduced.");
    }

    /// <summary>The delegate retains all four pinned metadata rows and nullable-oblivious signatures.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check keeps the complete generated delegate surface in one reviewable unit.")]
    public void DelegateMetadataMatchesPinnedContract()
    {
        var eventArgsType = typeof(GiveFeedbackEventArgs);
        var type = typeof(GiveFeedbackEventHandler);
        Require(type.Assembly == eventArgsType.Assembly, "The delegate must share the payload's PresentationCore owner.");
        Require(type.FullName == "System.Windows.GiveFeedbackEventHandler", "The delegate full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "The delegate type flags must match.");
        Require(type.BaseType == typeof(MulticastDelegate), "The delegate base type must match.");
        Require(type.GetInterfaces().Select(value => value.FullName).SequenceEqual(typeof(MulticastDelegate).GetInterfaces().Select(value => value.FullName)), "The delegate must not add interfaces.");

        var constructors = type.GetConstructors(DeclaredMembers);
        Require(constructors.Length == 1, "The delegate must expose one runtime constructor.");
        var constructor = constructors[0];
        Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Delegate constructor flags must match.");
        Require(constructor.MethodImplementationFlags == MethodImplAttributes.Runtime && constructor.GetMethodBody() is null, "The delegate constructor must be runtime implemented.");
        VerifyParameters(constructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        VerifyReferenceParameterOblivious(constructor.GetParameters()[0], "delegate constructor target");

        var methods = type.GetMethods(DeclaredMembers);
        Require(methods.Length == 3, "The delegate must declare Invoke, BeginInvoke and EndInvoke.");
        var invoke = type.GetMethod("Invoke", DeclaredMembers)!;
        var beginInvoke = type.GetMethod("BeginInvoke", DeclaredMembers)!;
        var endInvoke = type.GetMethod("EndInvoke", DeclaredMembers)!;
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
        Require(type.GetFields(DeclaredMembers).Length == 0 && type.GetProperties(DeclaredMembers).Length == 0 && type.GetEvents(DeclaredMembers).Length == 0, "The delegate must not declare fields, properties or events.");
        Require(type.TypeInitializer is null, "The delegate must not declare a static constructor.");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "The delegate must not declare nested types.");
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
    private static void VerifyAccessor(MethodInfo method, Type returnType, Type[] parameterTypes)
    {
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), method.Name + " flags must match.");
        Require(method.ReturnType == returnType, method.Name + " return type must match.");
        Require(!method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false), method.Name + " must remain an explicit accessor.");
        Require(method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(parameterTypes), method.Name + " parameter types must match.");
    }

    /// <summary>Checks a runtime-provided delegate method.</summary>
    private static void VerifyDelegateMethod(MethodInfo method, Type returnType, Type[] parameterTypes, string[] parameterNames)
    {
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot), method.Name + " flags must match.");
        Require(method.MethodImplementationFlags == MethodImplAttributes.Runtime && method.GetMethodBody() is null, method.Name + " must be runtime implemented.");
        Require(method.ReturnType == returnType, method.Name + " return type must match.");
        VerifyParameters(method, parameterTypes, parameterNames);
    }

    /// <summary>Checks exact parameter types, names and flags.</summary>
    private static void VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        Require(parameters.Length == types.Length && parameters.Length == names.Length, method.Name + " parameter arity must match.");
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(parameters[index].ParameterType == types[index], method.Name + " parameter type must match.");
            Require(parameters[index].Name == names[index], method.Name + " parameter name must match.");
            Require(parameters[index].Attributes == ParameterAttributes.None, method.Name + " parameter flags must remain empty.");
        }
    }

    /// <summary>Checks a genuine mutable private backing field.</summary>
    private static void VerifyMutablePrivateField(FieldInfo field, Type fieldType)
    {
        Require(field.Attributes == FieldAttributes.Private, field.Name + " flags must match.");
        Require(field.FieldType == fieldType, field.Name + " type must match.");
        Require(!field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false), field.Name + " must remain explicit storage.");
    }

    /// <summary>Checks that a reference parameter remains nullable-oblivious.</summary>
    private static void VerifyReferenceParameterOblivious(ParameterInfo parameter, string label) =>
        Require(s_nullability.Create(parameter).ReadState == NullabilityState.Unknown, label + " must remain nullable-oblivious.");

    /// <summary>Throws when a contract assertion fails.</summary>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
