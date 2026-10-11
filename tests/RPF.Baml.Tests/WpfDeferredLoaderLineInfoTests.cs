// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using DeferredFixture;
using PresentationXamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Baml.Tests;

/// <summary>Checks line-consumer interface dispatch in WPF deferred loader state.</summary>
/// <remarks>Callback ordering and line-zero behavior follow pinned WPF loader source.</remarks>
public sealed class WpfDeferredLoaderLineInfoTests
{
    /// <summary>The first nonzero line.</summary>
    private const int FirstLine = 3;

    /// <summary>The first nonzero position.</summary>
    private const int FirstPosition = 5;

    /// <summary>The position paired with the zero-line record.</summary>
    private const int ZeroLinePosition = 9;

    /// <summary>The second nonzero line.</summary>
    private const int SecondLine = 19;

    /// <summary>The second nonzero position.</summary>
    private const int SecondPosition = 7;

    /// <summary>The final duplicate-member line.</summary>
    private const int DuplicateLine = 27;

    /// <summary>The final duplicate-member position.</summary>
    private const int DuplicatePosition = 4;

    /// <summary>The first forwarded line event.</summary>
    private const string FirstLineEvent = "line:3:5";

    /// <summary>The repeated second forwarded line event.</summary>
    private const string SecondLineEvent = "line:19:7";

    /// <summary>The ordinary test value.</summary>
    private const string TestValue = "value";

    /// <summary>Dispatches line information through the supplied writer's explicit interface.</summary>
    /// <param name="provide">Whether the interface opts into line information.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredWriterUsesItsExplicitConsumerAsync(bool provide)
    {
        var nodes = CreateNodes(true, false, false);
        using var reader = nodes.GetReader();
        var trace = new TraceState { Provide = provide };
        var factory = new RecordingFactory(reader.SchemaContext, trace);
        var state = CreateDeferredState(reader, factory);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(trace.GetterCalls).IsEqualTo(0);
        Run(state);
        await Assert.That(trace.GetterCalls).IsEqualTo(1);
        string[] expected = provide
            ? [FirstLineEvent, nameof(XamlNodeType.StartObject), nameof(XamlNodeType.StartMember), SecondLineEvent,
                nameof(XamlNodeType.Value), SecondLineEvent, nameof(XamlNodeType.EndMember), SecondLineEvent, nameof(XamlNodeType.EndObject)]
            : [nameof(XamlNodeType.StartObject), nameof(XamlNodeType.StartMember), nameof(XamlNodeType.Value),
                nameof(XamlNodeType.EndMember), nameof(XamlNodeType.EndObject)];
        await CheckEvents(trace.Events, expected);
        var writer = GetWriter(state);
        writer.Close();
        var value = (WpfDeferredLoaderLineInfoProbe)writer.Result;
        await Assert.That(value.Value).IsEqualTo(TestValue);
    }

    /// <summary>Skips the consumer getter when the reader has no line information.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineLessReaderDoesNotQueryConsumerAsync()
    {
        var nodes = CreateNodes(false, false, false);
        using var reader = nodes.GetReader();
        var failure = new InvalidOperationException("unexpected capability query");
        var trace = new TraceState { Provide = true, GetterFailure = failure };
        var state = CreateDeferredState(reader, new RecordingFactory(reader.SchemaContext, trace));
        Run(state);
        await Assert.That(trace.GetterCalls).IsEqualTo(0);
        string[] expected =
        [
            nameof(XamlNodeType.StartObject),
            nameof(XamlNodeType.StartMember),
            nameof(XamlNodeType.Value),
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
        ];
        await CheckEvents(trace.Events, expected);
    }

    /// <summary>Checks capability once before reading even when the reader has no nodes.</summary>
    /// <param name="hasLineInfo">Whether the empty reader advertises line information.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyReaderChecksCapabilityOnlyWhenLineInfoExistsAsync(bool hasLineInfo)
    {
        var nodes = CreateNodes(hasLineInfo, true, false);
        using var reader = nodes.GetReader();
        var trace = new TraceState { Provide = true };
        var state = CreateDeferredState(reader, new RecordingFactory(reader.SchemaContext, trace));
        await Assert.That(trace.GetterCalls).IsEqualTo(0);
        await Assert.That(Step(state)).IsFalse();
        await Assert.That(Step(state)).IsFalse();
        await Assert.That(trace.GetterCalls).IsEqualTo(hasLineInfo ? 1 : 0);
        await Assert.That(trace.Events.Count).IsEqualTo(0);
    }

    /// <summary>Surfaces a capability callback failure before advancing the reader or writing nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapabilityFailureOccursAtFirstStepBeforeReadAsync()
    {
        var nodes = CreateNodes(true, false, false);
        using var reader = nodes.GetReader();
        var failure = new InvalidOperationException("line capability failure");
        var trace = new TraceState { GetterFailure = failure };
        var state = CreateDeferredState(reader, new RecordingFactory(reader.SchemaContext, trace));
        await Assert.That(trace.GetterCalls).IsEqualTo(0);
        var error = await Assert.That(() => Step(state)).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(error, failure)).IsTrue();
        await Assert.That(trace.GetterCalls).IsEqualTo(1);
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.None);
        await Assert.That(trace.Events.Count).IsEqualTo(0);
    }

    /// <summary>Surfaces a line callback failure after reading but before forwarding the node.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineCallbackFailurePrecedesNodeWriteAsync()
    {
        var nodes = CreateNodes(true, false, false);
        using var reader = nodes.GetReader();
        var failure = new InvalidOperationException("line callback failure");
        var trace = new TraceState { Provide = true, SetFailure = failure };
        var state = CreateDeferredState(reader, new RecordingFactory(reader.SchemaContext, trace));
        var error = await Assert.That(() => Step(state)).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(error, failure)).IsTrue();
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(trace.GetterCalls).IsEqualTo(1);
        await Assert.That(trace.Events.Count).IsEqualTo(1);
        await Assert.That(trace.Events[0]).IsEqualTo(FirstLineEvent);
    }

    /// <summary>Surfaces a writer factory failure before querying capability or reading the stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryFailurePrecedesCapabilityAndReadAsync()
    {
        var nodes = CreateNodes(true, false, false);
        using var reader = nodes.GetReader();
        var failure = new InvalidOperationException("writer factory failure");
        var trace = new TraceState { Provide = true };
        var factory = new RecordingFactory(reader.SchemaContext, trace) { Failure = failure };
        var error = await Assert.That(() => CreateDeferredState(reader, factory)).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(error, failure)).IsTrue();
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(trace.GetterCalls).IsEqualTo(0);
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.None);
        await Assert.That(trace.Events.Count).IsEqualTo(0);
    }

    /// <summary>Preserves base writer diagnostics when the explicit consumer forwards line information.</summary>
    /// <param name="provide">Whether the consumer opts into line information.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitConsumerControlsBaseWriterCoordinatesAsync(bool provide)
    {
        var nodes = CreateNodes(true, false, true);
        using var reader = nodes.GetReader();
        var trace = new TraceState { Provide = provide };
        var state = CreateDeferredState(reader, new RecordingFactory(reader.SchemaContext, trace));
        var error = await Assert.That(() => Run(state)).Throws<XamlDuplicateMemberException>();
        await Assert.That(error!.LineNumber).IsEqualTo(provide ? DuplicateLine : 0);
        await Assert.That(error.LinePosition).IsEqualTo(provide ? DuplicatePosition : 0);
        await Assert.That(trace.GetterCalls).IsEqualTo(1);
    }

    /// <summary>Keeps the ordinary constructor's concrete writer line diagnostics intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryStateUsesBaseWriterCoordinatesAsync()
    {
        var nodes = CreateNodes(true, false, true);
        using var reader = nodes.GetReader();
        var state = CreateOrdinaryState(reader);
        var error = await Assert.That(() => Run(state)).Throws<XamlDuplicateMemberException>();
        await Assert.That(error!.LineNumber).IsEqualTo(DuplicateLine);
        await Assert.That(error.LinePosition).IsEqualTo(DuplicatePosition);
        await Assert.That(error.DuplicateMember.Name).IsEqualTo(nameof(WpfDeferredLoaderLineInfoProbe.Value));
    }

    /// <summary>Distinguishes factory failures from capability failures during lazy resource loading.</summary>
    /// <param name="failFactory">Whether the writer factory itself throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredDictionaryWrapsCapabilityFailureButNotFactoryFailureAsync(bool failFactory)
    {
        const int uidDirectiveId = -2;
        const string resourceKey = "target";
        var failure = new InvalidOperationException("distinct deferred callback failure");
        var trace = new TraceState { Provide = true, GetterFailure = failFactory ? null : failure };
        var factory = new RecordingFactory(new XamlSchemaContext(), trace) { Failure = failFactory ? failure : null };
        var fixtureType = typeof(DeferrableContentBridgeIntegrationUidTests);
        var getFixture = fixtureType.GetMethod("GetFixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = (byte[])Invoke(getFixture, null, uidDirectiveId, typeof(DeferrableContentBridgeIntegrationUidProbe))!;
        await using var stream = new MemoryStream(bytes, false);
        var dictionary = new DictionaryRoot();
        var load = fixtureType.GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static)!;
        _ = Invoke(load, null, dictionary, stream, factory);
        await Assert.That(factory.Calls).IsEqualTo(0);

        if (failFactory)
        {
            var error = await Assert.That(() => _ = dictionary[resourceKey]).Throws<InvalidOperationException>();
            await Assert.That(ReferenceEquals(error, failure)).IsTrue();
        }
        else
        {
            var error = await Assert.That(() => _ = dictionary[resourceKey]).Throws<PresentationXamlParseException>();
            await Assert.That(ReferenceEquals(error!.InnerException, failure)).IsTrue();
        }

        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(trace.GetterCalls).IsEqualTo(failFactory ? 0 : 1);
        await Assert.That(trace.Events.Count).IsEqualTo(0);
    }

    /// <summary>Builds a small line-aware or line-less XAML node stream.</summary>
    /// <param name="hasLineInfo">Whether to emit line records.</param>
    /// <param name="empty">Whether to omit all XAML nodes.</param>
    /// <param name="duplicate">Whether to append a duplicate member.</param>
    /// <returns>The completed node list.</returns>
    private static XamlNodeList CreateNodes(bool hasLineInfo, bool empty, bool duplicate)
    {
        var schema = new XamlSchemaContext();
        var nodes = new XamlNodeList(schema);
        var writer = nodes.Writer;
        var line = (IXamlLineInfoConsumer)writer;
        if (hasLineInfo)
        {
            line.SetLineInfo(FirstLine, FirstPosition);
        }

        if (!empty)
        {
            var type = schema.GetXamlType(typeof(WpfDeferredLoaderLineInfoProbe));
            var member = type.GetMember(nameof(WpfDeferredLoaderLineInfoProbe.Value));
            writer.WriteStartObject(type);
            if (hasLineInfo)
            {
                line.SetLineInfo(0, ZeroLinePosition);
            }

            writer.WriteStartMember(member);
            if (hasLineInfo)
            {
                line.SetLineInfo(SecondLine, SecondPosition);
            }

            writer.WriteValue(TestValue);
            writer.WriteEndMember();
            if (duplicate)
            {
                line.SetLineInfo(DuplicateLine, DuplicatePosition);
                writer.WriteStartMember(member);
                writer.WriteValue(TestValue);
                writer.WriteEndMember();
            }

            writer.WriteEndObject();
        }

        writer.Close();
        return nodes;
    }

    /// <summary>Creates deferred state with a caller-supplied writer factory.</summary>
    /// <param name="reader">The node reader.</param>
    /// <param name="factory">The writer factory.</param>
    /// <returns>The internal state instance.</returns>
    private static object CreateDeferredState(System.Xaml.XamlReader reader, IXamlObjectWriterFactory factory)
    {
        var constructor = GetStateType().GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(System.Xaml.XamlReader), typeof(object), typeof(bool), typeof(IXamlObjectWriterFactory), typeof(XamlObjectWriterSettings)],
            null)!;
        return Invoke(constructor, null, reader, new object(), false, factory, new XamlObjectWriterSettings())!;
    }

    /// <summary>Creates ordinary state using its native concrete writer.</summary>
    /// <param name="reader">The node reader.</param>
    /// <returns>The internal state instance.</returns>
    private static object CreateOrdinaryState(System.Xaml.XamlReader reader)
    {
        var constructor = GetStateType().GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(System.Xaml.XamlReader), typeof(IStyleConnector)],
            null)!;
        return Invoke(constructor, null, reader, null)!;
    }

    /// <summary>Finds the internal WPF loader state.</summary>
    /// <returns>The state type.</returns>
    private static Type GetStateType() => typeof(ResourceDictionary).Assembly.GetType("System.Windows.Markup.WpfXamlLoaderState", true)!;

    /// <summary>Reads and transforms a single node.</summary>
    /// <param name="state">The loader state.</param>
    /// <returns>Whether a node was processed.</returns>
    private static bool Step(object state) =>
        (bool)Invoke(GetStateType().GetMethod("ReadAndTransformOneNode", BindingFlags.NonPublic | BindingFlags.Instance)!, state)!;

    /// <summary>Transforms all nodes through the state.</summary>
    /// <param name="state">The loader state.</param>
    private static void Run(object state) =>
        _ = Invoke(GetStateType().GetMethod("TransformAllNodes", BindingFlags.NonPublic | BindingFlags.Instance)!, state);

    /// <summary>Gets the object writer held by the state.</summary>
    /// <param name="state">The loader state.</param>
    /// <returns>The actual writer.</returns>
    private static XamlObjectWriter GetWriter(object state) =>
        (XamlObjectWriter)GetStateType().GetProperty("Writer", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(state)!;

    /// <summary>Invokes reflection without changing the identity of user callback exceptions.</summary>
    /// <param name="member">The reflected member.</param>
    /// <param name="target">The invocation target.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The invocation result.</returns>
    private static object? Invoke(MethodBase member, object? target, params object?[] arguments)
    {
        try
        {
            return member switch
            {
                ConstructorInfo constructor => constructor.Invoke(arguments),
                MethodInfo method => method.Invoke(target, arguments),
                _ => throw new ArgumentException("Unsupported reflected member.", nameof(member)),
            };
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Checks event order without ignoring duplicates.</summary>
    /// <param name="actual">The observed events.</param>
    /// <param name="expected">The expected events.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckEvents(List<string> actual, string[] expected)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(actual[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Retains per-test consumer observations.</summary>
    private sealed class TraceState
    {
        /// <summary>Gets or sets whether the consumer accepts line information.</summary>
        internal bool Provide { get; set; }

        /// <summary>Gets or sets the capability failure.</summary>
        internal Exception? GetterFailure { get; set; }

        /// <summary>Gets or sets the line callback failure.</summary>
        internal Exception? SetFailure { get; set; }

        /// <summary>Gets or sets the capability getter count.</summary>
        internal int GetterCalls { get; set; }

        /// <summary>Gets the ordered line and node events.</summary>
        internal List<string> Events { get; } = [];
    }

    /// <summary>Returns a writer whose line consumer is explicitly reimplemented.</summary>
    /// <param name="schema">The shared schema context.</param>
    /// <param name="trace">The per-test observations.</param>
    private sealed class RecordingFactory(XamlSchemaContext schema, TraceState trace) : IXamlObjectWriterFactory
    {
        /// <summary>Gets or sets a factory failure.</summary>
        internal Exception? Failure { get; init; }

        /// <summary>Gets the factory call count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Calls++;
            if (Failure is not null)
            {
                throw Failure;
            }

            return new RecordingWriter(schema, trace);
        }
    }

    /// <summary>Records explicit line-interface calls and forwards nodes to the base writer.</summary>
    /// <param name="schema">The shared schema context.</param>
    /// <param name="trace">The per-test observations.</param>
    private sealed class RecordingWriter(XamlSchemaContext schema, TraceState trace) :
        XamlObjectWriter(schema), IXamlLineInfoConsumer
    {
        /// <inheritdoc/>
        bool IXamlLineInfoConsumer.ShouldProvideLineInfo
        {
            get
            {
                trace.GetterCalls++;
                if (trace.GetterFailure is not null)
                {
                    throw trace.GetterFailure;
                }

                return trace.Provide;
            }
        }

        /// <inheritdoc/>
        public override void WriteStartObject(XamlType xamlType)
        {
            trace.Events.Add(nameof(XamlNodeType.StartObject));
            base.WriteStartObject(xamlType);
        }

        /// <inheritdoc/>
        public override void WriteStartMember(XamlMember property)
        {
            trace.Events.Add(nameof(XamlNodeType.StartMember));
            base.WriteStartMember(property);
        }

        /// <inheritdoc/>
        public override void WriteValue(object value)
        {
            trace.Events.Add(nameof(XamlNodeType.Value));
            base.WriteValue(value);
        }

        /// <inheritdoc/>
        public override void WriteEndMember()
        {
            trace.Events.Add(nameof(XamlNodeType.EndMember));
            base.WriteEndMember();
        }

        /// <inheritdoc/>
        public override void WriteEndObject()
        {
            trace.Events.Add(nameof(XamlNodeType.EndObject));
            base.WriteEndObject();
        }

        /// <inheritdoc/>
        void IXamlLineInfoConsumer.SetLineInfo(int lineNumber, int linePosition)
        {
            trace.Events.Add($"line:{lineNumber}:{linePosition}");
            if (trace.SetFailure is not null)
            {
                throw trace.SetFailure;
            }

            SetLineInfo(lineNumber, linePosition);
        }
    }
}
