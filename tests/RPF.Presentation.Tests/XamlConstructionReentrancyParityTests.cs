// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks construction callbacks against the checked-in WPF object-writer source.</summary>
/// <remarks>
/// Expectations derive from Guidance/XamlObjectWriter.cs.txt in XamlMarkupReceiverParityV1172,
/// especially Logic_CreateAndAssignToParentStart, Logic_BeginInit and WriteEndObject.
/// ClrObjectRuntime.InitializationGuard dispatches through ISupportInitialize even when its
/// XAML type argument is null. These are source-derived checks, not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The factory method written into the construction directive.</summary>
    private const string FactoryName = nameof(ConstructionRoot.Create);

    /// <summary>The after-properties calls before failure and after typed recovery.</summary>
    private const int BothAfterPropertiesCalls = 2;

    /// <summary>The supplied-root initialization calls before and after Clear.</summary>
    private const int BothBeginCalls = 2;

    /// <summary>The abandoned instance and the fresh instance constructed after Clear.</summary>
    private const int BothConstructedRoots = 2;

    /// <summary>The constructor event shared by both reflected fixture types.</summary>
    private const string ConstructorEvent = "Constructor";

    /// <summary>The lifecycle prefix for a constructor invocation.</summary>
    private const string ConstructorPrefix = "Constructor,";

    /// <summary>The lifecycle prefix for a factory invocation.</summary>
    private const string FactoryPrefix = "Constructor,Factory,";

    /// <summary>The label used to prove assignment after scope recovery.</summary>
    private const string AssignedLabel = "assigned";

    /// <summary>The initialization start event.</summary>
    private const string BeginEvent = "BeginInit";

    /// <summary>The initialization end event.</summary>
    private const string EndEvent = "EndInit";

    /// <summary>The root connection event.</summary>
    private const string ConnectEvent = "Connect";

    /// <summary>The generated initialization event.</summary>
    private const string InitializeComponentEvent = "InitializeComponent";

    /// <summary>The source line retained through reentrant Clear.</summary>
    private const int ReentrantLine = 17;

    /// <summary>The source column retained through reentrant Clear.</summary>
    private const int ReentrantColumn = 9;

    /// <summary>The initial null invocation and the later successful invocation.</summary>
    private const int BothInvokerAttempts = 2;

    /// <summary>The fixture's construction and initialization events without writer-hook event recording.</summary>
    private const string InitializedRootEvents = "Constructor,BeginInit,Connect,EndInit";

    /// <summary>The value returned by the custom string invoker after its initial null result.</summary>
    private const string CustomStringValue = "custom-invoker-value";

    /// <summary>The URI setter event observed before construction callbacks.</summary>
    private const string BaseUriEvent = "BaseUri";

    /// <summary>Constructors and factories retain ordinary initialization and callback ordering.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <param name="member">Whether a member triggers construction before the end-object node.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ConstructionWithoutReentryPreservesLifecycle(bool factory, bool member)
    {
        using var context = ConstructionContext.Create(factory);
        context.StartRoot();
        if (member)
        {
            WriteLabel(context.Writer, context.RootType);
        }

        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        var root = context.Roots[0];
        var prefix = factory ? FactoryPrefix : ConstructorPrefix;
        var assignment = member ? "Label," : string.Empty;
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,{assignment}AfterProperties,EndInit,AfterEndInit");
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionId).IsEqualTo(0);
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>A constructor return after Clear populates the active untyped scope.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <param name="twice">Whether the callback clears the writer twice.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ClearDuringMemberConstructionRetainsReturnedIdentity(bool factory, bool twice)
    {
        using var context = ConstructionContext.Create(factory);
        context.OnConstruction = () => Clear(context.Writer, twice);
        context.StartRoot();
        context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        var prefix = factory ? FactoryPrefix : ConstructorPrefix;

        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,Connect,AfterBeginInit,BeforeProperties");
        await Assert.That(context.Writer.Result).IsEqualTo(factory ? FactoryName : null);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.Before.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before[0]).IsSameReferenceAs(root);
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlObjectWriterException>();

        // StartObject supplies a type to the scope that already holds the constructor's return.
        context.Writer.WriteStartObject(context.RootType);
        WriteLabel(context.Writer, context.RootType);
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.Label).IsEqualTo(AssignedLabel);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,Label,AfterProperties,EndInit,AfterEndInit");
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>Reentrant Clear preserves the context coordinates used by later writer errors.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearDuringConstructionRetainsErrorLineCoordinates(bool factory)
    {
        using var context = ConstructionContext.Create(factory);
        context.Writer.SetLineInfo(ReentrantLine, ReentrantColumn);
        context.OnConstruction = context.Writer.Clear;
        context.StartRoot();
        context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
        var exception = await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.LineNumber).IsEqualTo(ReentrantLine);
        await Assert.That(exception.LinePosition).IsEqualTo(ReentrantColumn);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
    }

    /// <summary>Construction directives remain late when a returned instance is reused after Clear.</summary>
    /// <param name="directiveName">The text construction directive rejected after instance creation.</param>
    /// <param name="clear">Whether construction first clears the writer and reuses its returned instance.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(XamlLanguage.Arguments), false)]
    [Arguments(nameof(XamlLanguage.Arguments), true)]
    [Arguments(nameof(XamlLanguage.FactoryMethod), false)]
    [Arguments(nameof(XamlLanguage.FactoryMethod), true)]
    [Arguments(nameof(XamlLanguage.PositionalParameters), false)]
    [Arguments(nameof(XamlLanguage.PositionalParameters), true)]
    [Arguments(nameof(XamlLanguage.TypeArguments), false)]
    [Arguments(nameof(XamlLanguage.TypeArguments), true)]
    public async Task ExistingInstanceRejectsLateConstructionDirective(string directiveName, bool clear)
    {
        using var context = ConstructionContext.Create(false);
        context.OnConstruction = clear ? context.Writer.Clear : null;
        context.StartRoot();
        context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
        if (clear)
        {
            context.Writer.WriteStartObject(context.RootType);
        }
        else
        {
            context.Writer.WriteEndMember();
        }

        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        var directive = directiveName == nameof(XamlLanguage.PositionalParameters)
            ? XamlLanguage.PositionalParameters
            : context.Writer.SchemaContext.GetXamlDirective(XamlLanguage.Xaml2006Namespace, directiveName);
        var exception = await Assert.That(() => context.Writer.WriteStartMember(directive)).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.InnerException).IsNull();
        await Assert.That(exception.Message).IsEqualTo($"Construction directive '{directive.Name}' must be an attribute or the first property element.");
        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.Before.Count).IsEqualTo(1);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(root.Label).IsEqualTo(string.Empty);
        await Assert.That(() => context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)))).Throws<XamlObjectWriterException>();
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        var completed = await AssertLateDirectiveEndMemberState(context, directive);
        await Assert.That(context.After.Count).IsEqualTo(completed ? 1 : 0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(completed ? 1 : 0);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(completed ? root : null);

        context.Writer.Clear();
        context.OnConstruction = null;
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(context.Roots[^1]);
        await Assert.That(context.Roots[^1]).IsNotSameReferenceAs(root);
    }

    /// <summary>A custom invoker's null result leaves construction pending for the next ordinary member.</summary>
    /// <param name="hooks">Whether writer handlers require nonnull event-argument instances.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullCustomInvokerResultRetriesAtNextOrdinaryMember(bool hooks)
    {
        var schema = new XamlSchemaContext();
        NullThenInstanceType type = new(typeof(ConstructionRoot), schema, static () => new ConstructionRoot());
        var invoker = (NullThenInstanceInvoker)type.Invoker;
        List<object?> afterBegin = [];
        List<object?> before = [];
        List<object?> after = [];
        List<object?> afterEnd = [];
        using var writer = new XamlObjectWriter(schema, new()
        {
            AfterBeginInitHandler = hooks ? (_, args) => afterBegin.Add(args.Instance) : null,
            BeforePropertiesHandler = hooks ? (_, args) => before.Add(args.Instance) : null,
            AfterPropertiesHandler = hooks ? (_, args) => after.Add(args.Instance) : null,
            AfterEndInitHandler = hooks ? (_, args) => afterEnd.Add(args.Instance) : null,
        });
        writer.WriteStartObject(type);
        await AssertNullInvokerMemberStart(writer, type.GetMember(nameof(ConstructionRoot.Label)), hooks);
        await Assert.That(invoker.Calls).IsEqualTo(1);
        await Assert.That(invoker.Instance).IsNull();
        await Assert.That(afterBegin.Count).IsEqualTo(0);
        await Assert.That(before.Count).IsEqualTo(0);
        await Assert.That(writer.Result).IsNull();
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(ConstructionRoot.Payload)));
        await Assert.That(invoker.Calls).IsEqualTo(BothInvokerAttempts);
        await Assert.That(invoker.Instance).IsNotNull();
        var root = (ConstructionRoot)invoker.Instance!;
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(invoker.Calls).IsEqualTo(BothInvokerAttempts);
        await Assert.That(writer.Result).IsSameReferenceAs(root);
        await AssertCompletedInvokerHooks(afterBegin, before, after, afterEnd, root, hooks);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo(InitializedRootEvents);
    }

    /// <summary>A custom string invoker participates in null-result retry without an empty-string shortcut.</summary>
    /// <param name="hooks">Whether writer handlers require nonnull event-argument instances.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomStringInvokerRetriesAfterNullResult(bool hooks)
    {
        var schema = new XamlSchemaContext();
        NullThenInstanceType type = new(typeof(string), schema, static () => CustomStringValue);
        var invoker = (NullThenInstanceInvoker)type.Invoker;
        List<object?> afterBegin = [];
        List<object?> before = [];
        List<object?> after = [];
        List<object?> afterEnd = [];
        using var writer = new XamlObjectWriter(schema, new()
        {
            AfterBeginInitHandler = hooks ? (_, args) => afterBegin.Add(args.Instance) : null,
            BeforePropertiesHandler = hooks ? (_, args) => before.Add(args.Instance) : null,
            AfterPropertiesHandler = hooks ? (_, args) => after.Add(args.Instance) : null,
            AfterEndInitHandler = hooks ? (_, args) => afterEnd.Add(args.Instance) : null,
        });
        writer.WriteStartObject(type);
        await AssertNullInvokerMemberStart(writer, XamlLanguage.Name, hooks);
        await Assert.That(invoker.Calls).IsEqualTo(1);
        await Assert.That(invoker.Instance).IsNull();
        await Assert.That(afterBegin.Count).IsEqualTo(0);
        await Assert.That(before.Count).IsEqualTo(0);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(invoker.Calls).IsEqualTo(BothInvokerAttempts);
        await Assert.That(invoker.Instance).IsTypeOf<string>();
        await Assert.That(writer.Result).IsEqualTo(CustomStringValue);
        await Assert.That(writer.Result).IsSameReferenceAs(invoker.Instance);
        await AssertCompletedInvokerHooks(afterBegin, before, after, afterEnd, invoker.Instance!, hooks);
    }

    /// <summary>Default string construction reports its missing parameterless constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultStringEndObjectReportsMissingConstructor()
    {
        var begins = 0;
        var before = 0;
        using var writer = new XamlObjectWriter(new(), new()
        {
            AfterBeginInitHandler = (_, _) => begins++,
            BeforePropertiesHandler = (_, _) => before++,
        });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(string)));
        var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        writer.Clear();
        await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
        await Assert.That(exception.Message).IsEqualTo($"No matching constructor found on type '{typeof(string)}'. You can use the Arguments or FactoryMethod directives to construct this type.");
        await Assert.That(writer.Result).IsNull();
        await Assert.That(begins).IsEqualTo(0);
        await Assert.That(before).IsEqualTo(0);
    }

    /// <summary>A noncritical URI setter failure preserves WPF's dictionary-style wrapper and interrupted initialization.</summary>
    /// <param name="member">Whether an ordinary member triggers construction instead of EndObject.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructionUriSetterFailurePreservesNativeWrapperAndCallbackOrder(bool member)
    {
        const string baseUri = "https://example.test/construction.xaml";
        var failure = new InvalidOperationException("URI setter failed");
        using var context = ConstructionContext.Create(false);
        context.OnBeginRoot = root => root.BaseUriFailure = failure;
        context.StartRoot();
        context.Writer.WriteStartMember(XamlLanguage.Base);
        context.Writer.WriteValue(baseUri);
        context.Writer.WriteEndMember();
        context.Writer.SetLineInfo(ReentrantLine, ReentrantColumn);
        Action construct = member
            ? () => context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)))
            : context.Writer.WriteEndObject;
        var exception = await Assert.That(construct).Throws<XamlObjectWriterException>();
        var baseMessage = $"Add value to dictionary of type '{context.RootType}' threw an exception.";
        var expectedMessage = $"'{baseMessage}' Line number '{ReentrantLine}' and line position '{ReentrantColumn}'.";
        await Assert.That(exception!.Message).IsEqualTo(expectedMessage);
        await Assert.That(exception.InnerException).IsSameReferenceAs(failure);
        await Assert.That(exception.LineNumber).IsEqualTo(ReentrantLine);
        await Assert.That(exception.LinePosition).IsEqualTo(ReentrantColumn);
        await Assert.That(context.Writer.Result).IsEqualTo(baseUri);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(root.BaseUri!.OriginalString).IsEqualTo(baseUri);
        await Assert.That(root.ConnectionTarget).IsNull();
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{ConstructorPrefix}BeginInit,{BaseUriEvent}");
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.After.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        if (member)
        {
            context.Writer.WriteEndMember();
        }

        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(context.After[0]).IsSameReferenceAs(root);
        await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{ConstructorPrefix}BeginInit,{BaseUriEvent},AfterProperties,EndInit,AfterEndInit");
    }

    /// <summary>EndObject reads the cleared type after construction and can then recover the returned instance.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <param name="twice">Whether the callback clears the writer twice.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ClearDuringEndObjectConstructionReadsLiveTypeAndRetainsIdentity(bool factory, bool twice)
    {
        using var context = ConstructionContext.Create(factory);
        context.OnConstruction = () => Clear(context.Writer, twice);
        context.StartRoot();
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<NullReferenceException>();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        var prefix = factory ? FactoryPrefix : ConstructorPrefix;
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,AfterProperties");
        await Assert.That(context.Writer.Result).IsEqualTo(factory ? FactoryName : null);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);

        context.Writer.WriteStartObject(context.RootType);
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(context.After.Count).IsEqualTo(BothAfterPropertiesCalls);
        await Assert.That(context.After[0]).IsSameReferenceAs(root);
        await Assert.That(context.After[1]).IsSameReferenceAs(root);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,AfterProperties,AfterProperties,EndInit,AfterEndInit");
    }

    /// <summary>A constructor return targets the replacement nested scope left active by its callback.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <param name="member">Whether a member triggers the original construction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ReturnedObjectPopulatesReplacementNestedScope(bool factory, bool member)
    {
        var replacement = new ReplacementRoot();
        using var context = ConstructionContext.Create(factory);
        var replacementType = context.Writer.SchemaContext.GetXamlType(typeof(ReplacementRoot));
        context.OnConstruction = () =>
        {
            context.Writer.Clear();
            context.Writer.WriteStartObject(replacementType);
            context.Writer.WriteStartMember(replacementType.GetMember(nameof(ReplacementRoot.Child)));
            context.Writer.WriteStartObject(context.RootType);
        };
        context.OnReplacement = value => replacement = value;
        context.StartRoot();
        if (member)
        {
            context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
            context.Writer.WriteEndObject();
        }
        else
        {
            context.Writer.WriteEndObject();
        }

        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var child = context.Roots[0];
        await Assert.That(replacement.Child).IsSameReferenceAs(child);
        await Assert.That(child.ConnectionTarget).IsNull();
        await AssertHooksHaveIdentity(context, child);
        context.Writer.WriteEndMember();
        context.Writer.WriteEndObject();
        await Assert.That(context.Writer.Result).IsSameReferenceAs(replacement);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
    }

    /// <summary>Clear during supplied-root BeginInit keeps captured hook arguments and skips connection.</summary>
    /// <param name="twice">Whether the initialization callback clears twice.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SuppliedRootClearDuringBeginInitPreservesCapturedHookIdentity(bool twice)
    {
        var root = new ConstructionRoot();
        using var context = ConstructionContext.Create(false, root);
        root.OnBegin = () => Clear(context.Writer, twice);
        context.StartRoot();
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("Constructor,BeginInit,AfterBeginInit");
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(root.ConnectionTarget).IsNull();

        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("Constructor,BeginInit,AfterBeginInit,BeginInit,Connect,AfterBeginInit,AfterProperties,EndInit,AfterEndInit");
        await Assert.That(context.AfterBegin.Count).IsEqualTo(BothBeginCalls);
        await Assert.That(context.AfterBegin[1]).IsSameReferenceAs(root);
    }

    /// <summary>Scalar and namespace reentry leave an untyped scope containing the constructor's return.</summary>
    /// <param name="factory">Whether construction uses the static factory.</param>
    /// <param name="scalar">Whether the callback writes a scalar instead of a namespace.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ReentrantUntypedScopeRetainsReturnedObjectAndValueBoundary(bool factory, bool scalar)
    {
        using var context = ConstructionContext.Create(factory);
        var overwrittenValue = new object();
        context.OnConstruction = () =>
        {
            if (scalar)
            {
                context.Writer.WriteValue(overwrittenValue);
                return;
            }

            context.Writer.WriteNamespace(new("urn:construction-reentry", "reentry"));
        };
        context.StartRoot();
        await Assert.That(() => context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Payload)))).Throws<NullReferenceException>();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        var prefix = factory ? FactoryPrefix : ConstructorPrefix;
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,AfterBeginInit");
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(root.ConnectionTarget).IsNull();

        // Scalar reentry preserves the Value/EndMember boundary. Namespace reentry has no type.
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        if (scalar)
        {
            await Assert.That(() => context.Writer.WriteStartObject(context.RootType)).Throws<XamlObjectWriterException>();
        }

        // EndMember publishes the overwritten scope value before rejecting its null parent instance.
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlInternalException>();
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(context.Writer.Result).IsNotSameReferenceAs(overwrittenValue);

        // The failed assignment leaves that same scope available for a subsequent typed object.
        context.Writer.WriteStartObject(context.RootType);
        WriteLabel(context.Writer, context.RootType);
        await Assert.That(root.Label).IsEqualTo(AssignedLabel);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlInternalException>();
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.After[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{prefix}BeginInit,AfterBeginInit,Label,AfterProperties");

        context.Writer.Clear();
        context.OnConstruction = null;
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.ConstructionCount).IsEqualTo(BothConstructedRoots);
        var freshRoot = context.Roots[^1];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(freshRoot);
        await Assert.That(freshRoot).IsNotSameReferenceAs(root);
        await Assert.That(freshRoot.ConnectionTarget).IsSameReferenceAs(freshRoot);
    }

    /// <summary>GetObject under a construction directive observes the untyped frame after LiftScope.</summary>
    /// <param name="initialization">Whether to use initialization text instead of the early key directive.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DelayedConstructionGetObjectFailsBeforeInvokingConstructor(bool initialization)
    {
        using var context = ConstructionContext.Create(false);
        context.StartRoot();
        context.Writer.WriteStartMember(initialization ? XamlLanguage.Initialization : XamlLanguage.Key);
        await Assert.That(context.Roots.Count).IsEqualTo(0);

        // Native LiftScope changes depth without changing CurrentFrame; creation reads its null type.
        await Assert.That(() => context.Writer.WriteGetObject()).Throws<NullReferenceException>();
        await Assert.That(() => context.Writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        await Assert.That(context.Roots.Count).IsEqualTo(0);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();

        context.Writer.Clear();
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);

        // Clear preserves the old physical root below the replacement, so the replacement is not the document root.
        await Assert.That(root.ConnectionTarget).IsNull();
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>Failed lifted retrieval preserves a physical parent after its logical depth becomes zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedLiftedRetrievalRetainsPhysicalScopeAtLogicalDepthZero()
    {
        using var context = ConstructionContext.Create(false);
        context.StartRoot();
        context.Writer.WriteStartMember(XamlLanguage.Key);
        await Assert.That(() => context.Writer.WriteGetObject()).Throws<NullReferenceException>();
        context.Writer.WriteEndMember();

        // EndMember consumes the physical untyped child while preserving LiftScope's depth decrement.
        await Assert.That(() => context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)))).Throws<NullReferenceException>();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var abandoned = context.Roots[0];
        await Assert.That(string.Join(",", abandoned.Events)).IsEqualTo("Constructor,BeginInit");
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(abandoned.ConnectionTarget).IsNull();

        context.Writer.Clear();
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.ConstructionCount).IsEqualTo(BothConstructedRoots);
        var recovered = context.Roots[^1];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(recovered);
        await Assert.That(recovered).IsNotSameReferenceAs(abandoned);

        // The physical root retained below Clear's new frame remains the document-root candidate.
        await Assert.That(recovered.ConnectionTarget).IsNull();
        await AssertHooksHaveIdentity(context, recovered);
    }

    /// <summary>A qualified factory owner resolves independently of the declared return type.</summary>
    /// <param name="clear">Whether the qualified factory callback clears the writer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task QualifiedFactoryOwnerRetainsConstructionIdentity(bool clear)
    {
        using var context = ConstructionContext.Create(true);
        var ownerType = context.Writer.SchemaContext.GetXamlType(typeof(XamlConstructionReentrancyParityFactoryOwner));
        context.Writer.WriteNamespace(new(ownerType.PreferredXamlNamespace, "factory"));
        context.FactoryMethod = $"factory:{ownerType.Name}.{FactoryName}";
        context.OnConstruction = clear ? context.Writer.Clear : null;
        context.StartRoot();
        if (clear)
        {
            await Assert.That(() => context.Writer.WriteEndObject()).Throws<NullReferenceException>();
            await Assert.That(context.Writer.Result).IsEqualTo(context.FactoryMethod);
            context.Writer.WriteStartObject(context.RootType);
        }

        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.Before.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before[0]).IsSameReferenceAs(root);
        await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(root);
        await Assert.That(context.After.Count).IsEqualTo(clear ? BothAfterPropertiesCalls : 1);
    }

    /// <summary>Qualified factory owner resolution distinguishes missing prefixes from inaccessible types.</summary>
    /// <param name="hidden">Whether the namespace maps to an inaccessible owner instead of using a missing prefix.</param>
    /// <param name="member">Whether an ordinary member triggers construction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task QualifiedFactoryOwnerResolutionRejectsMissingPrefixAndInvisibleType(bool hidden, bool member)
    {
        using var context = ConstructionContext.Create(true);
        var ownerType = context.Writer.SchemaContext.GetXamlType(typeof(XamlConstructionReentrancyParityHiddenFactoryOwner));
        var prefix = hidden ? "hidden" : "unmapped";
        if (hidden)
        {
            await Assert.That(ownerType.UnderlyingType).IsSameReferenceAs(typeof(XamlConstructionReentrancyParityHiddenFactoryOwner));
            await Assert.That(ownerType.IsPublic).IsFalse();
            context.Writer.WriteNamespace(new(ownerType.PreferredXamlNamespace, prefix));
        }

        context.FactoryMethod = $"{prefix}:{ownerType.Name}.{FactoryName}";
        context.StartRoot();
        Action trigger = member
            ? () => context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)))
            : context.Writer.WriteEndObject;
        XamlException? exception = hidden
            ? await Assert.That(trigger).Throws<XamlObjectWriterException>()
            : await Assert.That(trigger).Throws<XamlParseException>();
        await Assert.That(exception!.InnerException).IsNull();
        await AssertQualifiedOwnerResolutionDiagnostic(exception, hidden, prefix, ownerType.Name);
        await Assert.That(context.Writer.Result).IsEqualTo(context.FactoryMethod);
        await Assert.That(context.ConstructionCount).IsEqualTo(0);
        await Assert.That(context.Roots.Count).IsEqualTo(0);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.After.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);

        context.Writer.Clear();
        context.FactoryMethod = FactoryName;
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(context.Roots[0]);
        await AssertHooksHaveIdentity(context, context.Roots[0]);
    }

    /// <summary>Assembly access authorizes an internal factory owner whose static factory remains public.</summary>
    /// <param name="authorized">Whether the writer receives access to the owner's exact assembly.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AssemblyAccessControlsInternalQualifiedFactoryOwner(bool authorized)
    {
        // The pinned official Windows runtime asset implements this permission as managed assembly identity data.
        var configureSettings = authorized ? await CreateAssemblyAccessConfiguration() : null;
        using var context = ConstructionContext.Create(true, configureSettings: configureSettings);
        var ownerType = context.Writer.SchemaContext.GetXamlType(typeof(XamlConstructionReentrancyParityHiddenFactoryOwner));
        await Assert.That(ownerType.IsPublic).IsFalse();
        await Assert.That(ownerType.UnderlyingType).IsSameReferenceAs(typeof(XamlConstructionReentrancyParityHiddenFactoryOwner));
        context.Writer.WriteNamespace(new(ownerType.PreferredXamlNamespace, "authorized"));
        context.FactoryMethod = $"authorized:{ownerType.Name}.{FactoryName}";
        context.StartRoot();
        if (!authorized)
        {
            var exception = await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsNull();
            await Assert.That(exception.Message).Contains(ownerType.Name);
            await Assert.That(context.ConstructionCount).IsEqualTo(0);
            await Assert.That(context.Roots.Count).IsEqualTo(0);
            await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
            await Assert.That(context.Before.Count).IsEqualTo(0);
            await Assert.That(context.Writer.Result).IsEqualTo(context.FactoryMethod);
            return;
        }

        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{FactoryPrefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,AfterProperties,EndInit,AfterEndInit");
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>The suspended constructor preserves an open arguments collection in its replacement scope.</summary>
    /// <param name="factory">Whether the suspended construction uses a static factory.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructionReturnPreservesOpenArgumentsCollection(bool factory)
    {
        using var context = ConstructionContext.Create(factory);
        context.OnConstruction = () =>
        {
            context.Writer.Clear();
            context.Writer.WriteStartObject(context.RootType);
            context.Writer.WriteStartMember(XamlLanguage.Arguments);
            context.Writer.WriteValue(new());
        };
        context.StartRoot();
        context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        context.Writer.WriteValue(new());
        context.Writer.WriteEndMember();
        context.Writer.WriteEndObject();
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>A completed root leaves its physical base frame available for value-less member closure.</summary>
    /// <param name="key">Whether the repeated root opens an early key instead of an ordinary member.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedRootAtLogicalDepthZeroAllowsValueLessEndMember(bool key)
    {
        using var context = ConstructionContext.Create(false);
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var first = context.Roots[0];
        context.StartRoot();
        context.Writer.WriteStartMember(key ? XamlLanguage.Key : context.RootType.GetMember(nameof(ConstructionRoot.Label)));
        context.Writer.WriteEndMember();
        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(context.Roots.Count).IsEqualTo(key ? 1 : BothConstructedRoots);
        await Assert.That(context.ConstructionCount).IsEqualTo(key ? 1 : BothConstructedRoots);
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(first.ConnectionTarget).IsSameReferenceAs(first);
        if (!key)
        {
            var second = context.Roots[^1];
            await Assert.That(second).IsNotSameReferenceAs(first);
            await Assert.That(second.ConnectionTarget).IsNull();
            await Assert.That(second.Label).IsEqualTo(string.Empty);
            await Assert.That(string.Join(",", second.Events)).IsEqualTo($"{ConstructorPrefix}BeginInit,AfterBeginInit,BeforeProperties");
        }

        await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlObjectWriterException>();
    }

    /// <summary>Arguments EndMember uses the untyped namespace scope's collection rather than its parent's list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArgumentsEndMemberAfterNamespaceRejectsMissingCurrentCollection()
    {
        using var context = ConstructionContext.Create(false);
        context.StartRoot();
        context.Writer.WriteStartMember(XamlLanguage.Arguments);
        context.Writer.WriteNamespace(new("urn:construction-arguments", "arguments"));
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<NullReferenceException>();
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<NullReferenceException>();
        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(context.ConstructionCount).IsEqualTo(0);
        await Assert.That(context.Roots.Count).IsEqualTo(0);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);

        context.Writer.Clear();
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(context.Writer.Result).IsSameReferenceAs(root);
        await AssertHooksHaveIdentity(context, root);
    }

    /// <summary>Factories reject null and incompatible returns before assigning or initializing the result.</summary>
    /// <param name="returnsNull">Whether the factory returns null instead of an incompatible instance.</param>
    /// <param name="member">Whether a member triggers the factory instead of an end-object node.</param>
    /// <param name="clear">Whether the factory clears the writer before returning.</param>
    /// <param name="replacement">Whether the factory also starts a replacement root scope.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false, false)]
    [Arguments(false, true, false, false)]
    [Arguments(true, false, false, false)]
    [Arguments(true, true, false, false)]
    [Arguments(false, false, true, false)]
    [Arguments(false, true, true, false)]
    [Arguments(true, false, true, false)]
    [Arguments(true, true, true, false)]
    [Arguments(false, false, true, true)]
    [Arguments(false, true, true, true)]
    [Arguments(true, false, true, true)]
    [Arguments(true, true, true, true)]
    public async Task InvalidFactoryReturnIsRejectedBeforeInitialization(bool returnsNull, bool member, bool clear, bool replacement)
    {
        using var context = ConstructionContext.Create(true);
        context.FactoryMethod = returnsNull ? nameof(ConstructionRoot.CreateNull) : nameof(ConstructionRoot.CreateIncompatible);
        var calls = 0;
        ConfigureInvalidFactoryReentry(context, clear, replacement, () => calls++);
        context.StartRoot();
        var exception = await Assert.That(() =>
        {
            if (member)
            {
                context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Label)));
                return;
            }

            context.Writer.WriteEndObject();
        }).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.InnerException).IsNull();
        await AssertRejectedFactoryDiagnostic(context, exception, returnsNull);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(context.Roots.Count).IsEqualTo(0);
        await Assert.That(context.ConstructionCount).IsEqualTo(0);
        await Assert.That(context.AfterBegin.Count).IsEqualTo(0);
        await Assert.That(context.Before.Count).IsEqualTo(0);
        await Assert.That(context.After.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        await Assert.That(context.Writer.Result).IsEqualTo(replacement ? null : context.FactoryMethod);
        if (replacement)
        {
            await AssertReplacementWasNotAssignedRejectedReturn(context);
            await Assert.That(calls).IsEqualTo(1);
        }

        context.Writer.Clear();
        context.FactoryMethod = FactoryName;
        context.StartRoot();
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(context.Roots[0]);
    }
}
