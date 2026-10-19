// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete passive QueryContinueDrag payload and handler contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Documentation",
    "SST1600",
    Justification = "Private reflected-member caches are described by the contract assertions that consume them.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1402",
    Justification = "The named undefined enum vector is intentionally local to its focused behavior case.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1471",
    Justification = "Numeric values are canonical enum, metadata-cardinality, and multicast-order contract vectors.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1004",
    Justification = "Small arrays express one-shot reflection and assertion vectors in focused tests.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "RCS1208",
    Justification = "The nested callback records successful observation without changing the dispatch under test.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST2221",
    Justification = "Reflection invocation is performed for its typed-dispatch side effects.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1110",
    Justification = "LINQ keeps the small reflected parameter-contract assertion explicit and reviewable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1100",
    Justification = "Small reflection inventories favor direct declarative comparisons in this contract test.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1000",
    Justification = "Assertion lambdas and reflection projections remain local to their focused contract cases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1442",
    Justification = "The complete declared-shape check intentionally holds one coherent metadata contract.")]
[NotInParallel]
public sealed class QueryContinueDragEventArgsTests
{
    /// <summary>The canonical resource base name.</summary>
    private const string ResourceBaseName = "System.Windows.QueryContinueDragEventArgsResources";

    /// <summary>The canonical invalid-action resource key.</summary>
    private const string InvalidActionResourceKey = "DragDrop_DragActionInvalid";

    private static readonly ConstructorInfo s_constructor = typeof(QueryContinueDragEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(bool), typeof(DragDropKeyStates)],
        null)!;

    private static readonly MethodInfo s_dispatch = typeof(QueryContinueDragEventArgs).GetMethod(
        "InvokeEventHandler",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;

    /// <summary>Every genuine key-state flag and both Escape states round-trip with canonical routed defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorPreservesEveryValidState()
    {
        DragDropKeyStates[] states =
        [
            DragDropKeyStates.None,
            DragDropKeyStates.LeftMouseButton,
            DragDropKeyStates.RightMouseButton,
            DragDropKeyStates.ShiftKey,
            DragDropKeyStates.ControlKey,
            DragDropKeyStates.MiddleMouseButton,
            DragDropKeyStates.AltKey,
            DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ControlKey | DragDropKeyStates.AltKey,
            DragDropKeyStates.LeftMouseButton | DragDropKeyStates.RightMouseButton |
                DragDropKeyStates.ShiftKey | DragDropKeyStates.ControlKey |
                DragDropKeyStates.MiddleMouseButton | DragDropKeyStates.AltKey,
        ];

        foreach (var state in states)
        {
            foreach (var escapePressed in new[] { false, true })
            {
                var args = Create(escapePressed, state);
                await Assert.That(args.EscapePressed).IsEqualTo(escapePressed);
                await Assert.That(args.KeyStates).IsEqualTo(state);
                await Assert.That(args.Action).IsEqualTo(DragAction.Continue);
                await Assert.That(args.RoutedEvent).IsNull();
                await Assert.That(args.Source).IsNull();
                await Assert.That(args.OriginalSource).IsNull();
                await Assert.That(args.Handled).IsFalse();
            }
        }
    }

    /// <summary>The genuine debug-only key-state check does not rewrite or reject undefined bits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndefinedKeyStateIsRetained()
    {
        var undefined = (DragDropKeyStates)64;
        var args = Create(true, undefined);
        await Assert.That(args.EscapePressed).IsTrue();
        await Assert.That(args.KeyStates).IsEqualTo(undefined);
        await Assert.That(args.Action).IsEqualTo(DragAction.Continue);
    }

    /// <summary>All three actions remain mutable, while undefined boundaries fail atomically.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActionAcceptsExactlyThreeValues()
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previousFormatting = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var args = Create(false, DragDropKeyStates.None);
            foreach (var action in new[] { DragAction.Continue, DragAction.Drop, DragAction.Cancel })
            {
                args.Action = action;
                await Assert.That(args.Action).IsEqualTo(action);
            }

            foreach (var invalid in new[] { (DragAction)(-1), (DragAction)3 })
            {
                var failure = await Assert.That(() => args.Action = invalid).Throws<ArgumentException>();
                await Assert.That(failure!.ParamName).IsNull();
                await Assert.That(failure.Message).IsEqualTo("'value' DragAction is not valid.");
                await Assert.That(args.Action).IsEqualTo(DragAction.Cancel);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousFormatting;
        }
    }

    /// <summary>Every canonical culture contains exactly the genuine key and exact pinned value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "SST1523",
        Justification = "The frozen resource vectors and diagnostics share one culture-restoring scope for the complete satellite contract.")]
    public async Task InvalidActionUsesEveryCanonicalCulture()
    {
        (string Name, string Value)[] values =
        [
            (string.Empty, "'{0}' DragAction is not valid."),
            ("cs", "Akce {0} DragAction není platná."),
            ("de", "{0}-DragAction ist ungültig."),
            ("es", "DragAction '{0}' no es válida."),
            ("fr", "DragAction '{0}' non valide."),
            ("it", "DragAction '{0}' non valido."),
            ("ja", "'{0}' DragAction は無効です。"),
            ("ko", "'{0}' DragAction이 잘못되었습니다."),
            ("pl", "Akcja „{0}” DragAction jest nieprawidłowa."),
            ("pt-BR", "DragAction '{0}' não é válido."),
            ("ru", "Недопустимое действие DragAction \"{0}\"."),
            ("tr", "'{0}' DragAction geçerli değil."),
            ("zh-Hans", "“{0}”DragAction 无效。"),
            ("zh-Hant", "'{0}' DragAction 無效。"),
        ];
        var previousUi = CultureInfo.CurrentUICulture;
        var previousFormatting = CultureInfo.CurrentCulture;
        var resources = new ResourceManager(ResourceBaseName, typeof(QueryContinueDragEventArgs).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (var (name, value) in values)
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var resourceSet = resources.GetResourceSet(culture, true, false);
                await Assert.That(resourceSet).IsNotNull();
                var entries = 0;
                foreach (DictionaryEntry entry in resourceSet!)
                {
                    await Assert.That(entry.Key).IsEqualTo(InvalidActionResourceKey);
                    ++entries;
                }

                await Assert.That(entries).IsEqualTo(1);
                await Assert.That(resourceSet.GetString(InvalidActionResourceKey)).IsEqualTo(value);

                var args = Create(false, DragDropKeyStates.None);
                args.Action = DragAction.Drop;
                var failure = await Assert.That(() => args.Action = (DragAction)int.MaxValue).Throws<ArgumentException>();
                var expected = string.Format(CultureInfo.CurrentCulture, value, "value");
                await Assert.That(failure is { ParamName: null }).IsTrue();
                await Assert.That(failure!.Message).IsEqualTo(expected);
                await Assert.That(args.Action).IsEqualTo(DragAction.Drop);
            }

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var french = Create(false, DragDropKeyStates.None);
            var fallback = await Assert.That(() => french.Action = (DragAction)int.MinValue).Throws<ArgumentException>();
            await Assert.That(fallback!.Message).IsEqualTo("DragAction 'value' non valide.");
        }
        finally
        {
            resources.ReleaseAllResources();
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousFormatting;
        }
    }

    /// <summary>The protected override invokes the typed multicast handler with exact identities and mutation order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedDispatchPreservesIdentityMutationAndMulticastOrder()
    {
        var sender = new object();
        var args = Create(false, DragDropKeyStates.ShiftKey);
        object? observedSender = null;
        QueryContinueDragEventArgs? observedArgs = null;
        var order = new List<int>();
        QueryContinueDragEventHandler first = (actualSender, e) =>
        {
            observedSender = actualSender;
            observedArgs = e;
            e.Action = DragAction.Drop;
            order.Add(1);
        };
        QueryContinueDragEventHandler second = (_, e) =>
        {
            if (e.Action == DragAction.Drop)
            {
                order.Add(2);
            }
        };

        s_dispatch.Invoke(args, [first + second, sender]);
        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedArgs).IsSameReferenceAs(args);
        await Assert.That(args.Action).IsEqualTo(DragAction.Drop);
        await Assert.That(order.SequenceEqual(new[] { 1, 2 })).IsTrue();

        QueryContinueDragEventHandler acceptsNulls = (actualSender, e) =>
        {
            observedSender = actualSender;
            observedArgs = e;
        };
        await Assert.That(acceptsNulls.GetType()).IsEqualTo(typeof(QueryContinueDragEventHandler));
        acceptsNulls(null!, null!);
        await Assert.That(observedSender).IsNull();
        await Assert.That(observedArgs).IsNull();
    }

    /// <summary>The public API, internal runtime constructor and delegate signature match the pinned contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check covers related metadata as one contract.")]
    public async Task MatchesPinnedShapeAndObliviousNullability()
    {
        var type = typeof(QueryContinueDragEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.QueryContinueDragEventArgs");
        await Assert.That(type.IsPublic && type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(RoutedEventArgs));
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0]).IsEqualTo(s_constructor);
        await Assert.That(s_constructor.IsAssembly).IsTrue();
        var constructorParameters = s_constructor.GetParameters();
        await Assert.That(constructorParameters.Select(parameter => parameter.ParameterType)
            .SequenceEqual(new[] { typeof(bool), typeof(DragDropKeyStates) })).IsTrue();
        await Assert.That(constructorParameters.Select(parameter => parameter.Name)
            .SequenceEqual(new[] { "escapePressed", "dragDropKeyStates" })).IsTrue();
        await Assert.That(constructorParameters.All(parameter => !parameter.IsOptional && !parameter.HasDefaultValue)).IsTrue();

        const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.GetFields(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public).Length).IsEqualTo(0);
        await Assert.That(type.GetProperties(DeclaredPublic).Length).IsEqualTo(3);
        await Assert.That(type.GetMethods(DeclaredPublic).Length).IsEqualTo(4);
        var escape = type.GetProperty(nameof(QueryContinueDragEventArgs.EscapePressed))!;
        var states = type.GetProperty(nameof(QueryContinueDragEventArgs.KeyStates))!;
        var action = type.GetProperty(nameof(QueryContinueDragEventArgs.Action))!;
        await Assert.That(escape.PropertyType == typeof(bool) && escape.GetMethod?.IsPublic == true && escape.SetMethod is null).IsTrue();
        await Assert.That(states.PropertyType == typeof(DragDropKeyStates) && states.GetMethod?.IsPublic == true && states.SetMethod is null).IsTrue();
        await Assert.That(action.PropertyType == typeof(DragAction) && action.GetMethod?.IsPublic == true && action.SetMethod?.IsPublic == true).IsTrue();
        await Assert.That(action.SetMethod!.GetParameters()[0].Name).IsEqualTo("value");
        await Assert.That(s_dispatch.IsFamily && s_dispatch.IsVirtual && s_dispatch.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs)).IsTrue();
        await Assert.That(s_dispatch.GetParameters().Select(parameter => parameter.ParameterType)
            .SequenceEqual(new[] { typeof(Delegate), typeof(object) })).IsTrue();
        await Assert.That(s_dispatch.GetParameters().Select(parameter => parameter.Name)
            .SequenceEqual(new[] { "genericHandler", "genericTarget" })).IsTrue();

        var handlerType = typeof(QueryContinueDragEventHandler);
        var invoke = handlerType.GetMethod("Invoke")!;
        var delegateParameters = invoke.GetParameters();
        await Assert.That(handlerType.Assembly == type.Assembly && handlerType.BaseType == typeof(MulticastDelegate) && handlerType.IsSealed).IsTrue();
        await Assert.That(handlerType.GetConstructors().Length).IsEqualTo(1);
        await Assert.That(handlerType.GetMethods(DeclaredPublic).Length).IsEqualTo(3);
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(delegateParameters.Select(parameter => parameter.ParameterType)
            .SequenceEqual(new[] { typeof(object), type })).IsTrue();
        await Assert.That(delegateParameters.Select(parameter => parameter.Name)
            .SequenceEqual(new[] { "sender", "e" })).IsTrue();
        var nullability = new NullabilityInfoContext();
        await Assert.That(nullability.Create(delegateParameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(delegateParameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Creates the internal payload through its genuine constructor shape.</summary>
    /// <param name="escapePressed">Whether Escape was pressed.</param>
    /// <param name="keyStates">The drag input flags.</param>
    /// <returns>The event data.</returns>
    private static QueryContinueDragEventArgs Create(bool escapePressed, DragDropKeyStates keyStates) =>
        (QueryContinueDragEventArgs)s_constructor.Invoke([escapePressed, keyStates]);
}
