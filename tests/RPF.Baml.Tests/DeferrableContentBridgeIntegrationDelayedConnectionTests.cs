// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks delayed ConnectionId records inside compiled collection Items.</summary>
/// <remarks>
/// Records are inserted into an authenticated WPF SDK fixture as protocol controls.
/// Expected node framing follows pinned WPF source; these are not native runtime receipts.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationDelayedConnectionTests
{
    /// <summary>The SDK fixture hash.</summary>
    private const string FixtureHash = "b759284994fdfe459e8ffc4f06380ccf8a19514fa110ec96fc25cde7432129a9";

    /// <summary>The SDK resource key.</summary>
    private const string ResourceKey = "after";

    /// <summary>The SDK nested node label.</summary>
    private const string FirstLabel = "first";

    /// <summary>The first synthetic connection identifier.</summary>
    private const int FirstId = 17;

    /// <summary>The second synthetic connection identifier.</summary>
    private const int SecondId = 23;

    /// <summary>The native sentinel that clears a delayed identifier.</summary>
    private const int ClearId = -1;

    /// <summary>The injected element-end line.</summary>
    private const int EndLine = 77;

    /// <summary>The injected element-end position.</summary>
    private const int EndPosition = 13;

    /// <summary>The number of connection nodes or callbacks in the ordering controls.</summary>
    private const int TwoConnections = 2;

    /// <summary>The offset from a connection member start to its end-member node.</summary>
    private const int ConnectionEndMemberOffset = 2;

    /// <summary>The offset from a connection member start to its enclosing end-object node.</summary>
    private const int ConnectionEndObjectOffset = 3;

    /// <summary>The BAML connection record kind.</summary>
    private const byte ConnectionRecord = 45;

    /// <summary>The BAML full-line record kind.</summary>
    private const byte LineRecord = 53;

    /// <summary>The complete connection record size.</summary>
    private const int ConnectionRecordLength = 5;

    /// <summary>Delays the latest connection until after Items closes at the element-end coordinates.</summary>
    /// <param name="first">The first delayed identifier.</param>
    /// <param name="second">The replacement or clearing identifier.</param>
    /// <param name="expected">The emitted identifier, or the clearing sentinel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FirstId, SecondId, SecondId)]
    [Arguments(FirstId, ClearId, ClearId)]
    [Arguments(-2, -2, -2)]
    public async Task DelayedIdsUseLastValueAndElementEndLocationAsync(int first, int second, int expected)
    {
        using var harness = new FragmentHarness();
        var fragment = GetResourceFragment();
        fragment = InsertAfter(fragment, ChildMarker(), Connection(first, second));
        fragment = InsertBeforeElementEnd(fragment);
        var nodes = harness.Translate(fragment);
        var connections = FindConnections(nodes);
        if (expected == ClearId)
        {
            await Assert.That(connections.Count).IsEqualTo(0);
            return;
        }

        await Assert.That(connections.Count).IsEqualTo(1);
        var position = connections[0];
        await Assert.That(nodes[position + 1].Value).IsEqualTo(expected);
        await Assert.That(nodes[position].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[position].Position).IsEqualTo(EndPosition);
        await Assert.That(nodes[position + 1].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[position + 1].Position).IsEqualTo(EndPosition);
        await Assert.That(nodes[position + ConnectionEndMemberOffset].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[position + ConnectionEndObjectOffset].Kind).IsEqualTo(XamlNodeType.EndObject);
        await AssertItemsClosedBeforeConnection(nodes, position);
    }

    /// <summary>An immediate identifier after a scalar property precedes an older delayed identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImmediateConnectionDoesNotClearPendingConnectionAsync()
    {
        using var harness = new FragmentHarness();
        var fragment = InsertAfter(GetResourceFragment(), ChildMarker(), Connection(FirstId));
        fragment = InsertAfter(fragment, PropertyMarker(), Connection(SecondId));
        fragment = InsertBeforeElementEnd(fragment);
        var nodes = harness.Translate(fragment);
        var connections = FindConnections(nodes);
        await Assert.That(connections.Count).IsEqualTo(TwoConnections);
        await Assert.That(nodes[connections[0] + 1].Value).IsEqualTo(SecondId);
        await Assert.That(nodes[connections[1] + 1].Value).IsEqualTo(FirstId);
        await Assert.That(nodes[connections[1]].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[connections[1]].Position).IsEqualTo(EndPosition);
    }

    /// <summary>An immediate negative-one identifier is emitted rather than treated as pending-state removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImmediateNegativeOneRemainsAConnectionNodeAsync()
    {
        using var harness = new FragmentHarness();
        var fragment = InsertBefore(GetResourceFragment(), ChildMarker(), Connection(ClearId));
        var nodes = harness.Translate(fragment);
        var connections = FindConnections(nodes);
        await Assert.That(connections.Count).IsEqualTo(1);
        await Assert.That(nodes[connections[0] + 1].Value).IsEqualTo(ClearId);
    }

    /// <summary>Rejects a truncated connection integer while Items is open.</summary>
    /// <param name="payloadLength">The number of remaining bytes in the integer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task TruncatedDelayedConnectionThrowsEndOfStreamAsync(int payloadLength)
    {
        using var harness = new FragmentHarness();
        var original = GetResourceFragment();
        var insertion = UniqueOffset(original, ChildMarker()) + ChildMarker().Length;
        var fragment = new byte[insertion + 1 + payloadLength];
        original.AsSpan(0, insertion).CopyTo(fragment);
        fragment[insertion] = ConnectionRecord;
        var error = await Assert.That(() => harness.Translate(fragment)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<EndOfStreamException>();
    }

    /// <summary>Uses captured parent duplicate settings and the actual connector root for both emitted IDs.</summary>
    /// <param name="skipDuplicates">Whether duplicate member checks are disabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConnectorReceivesImmediateThenDelayedConnectionAsync(bool skipDuplicates)
    {
        var bytes = GetSdkFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var fragment = InsertAfter(GetResourceFragment(), ChildMarker(), Connection(FirstId));
        fragment = InsertAfter(fragment, PropertyMarker(), Connection(SecondId));
        var root = new ConnectorRoot();
        var factory = new RecordingFactory(root, skipDuplicates);
        await using (var stream = new MemoryStream(ReplaceResourceFragment(bytes, fragment), false))
        {
            Load(root, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(root.Calls.Count).IsEqualTo(0);
        if (!skipDuplicates)
        {
            var error = await Assert.That(() => _ = root[ResourceKey]).Throws<System.Windows.Markup.XamlParseException>();
            await Assert.That(error!.InnerException).IsTypeOf<XamlDuplicateMemberException>();
            var duplicate = (XamlDuplicateMemberException)error.InnerException!;
            await Assert.That(ReferenceEquals(duplicate.DuplicateMember, XamlLanguage.ConnectionId)).IsTrue();
            await CheckCallbacks(root, expectedCalls: 1);
            return;
        }

        var result = (DeferrableContentBridgeIntegrationPopulatedParent)root[ResourceKey]!;
        await CheckCallbacks(root, expectedCalls: TwoConnections);
        await Assert.That(ReferenceEquals(root.Calls[0].Target, result.OriginalChildren[0])).IsTrue();
        await Assert.That(ReferenceEquals(root.Calls[1].Target, result.OriginalChildren[0])).IsTrue();
    }

    /// <summary>A throwing delayed connector observes the populated item before outer attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingDelayedConnectorRunsBeforeOuterAttachmentAsync()
    {
        var bytes = GetSdkFixture();
        var fragment = InsertAfter(GetResourceFragment(), ChildMarker(), Connection(FirstId));
        var root = new ConnectorRoot();
        var failure = new InvalidOperationException("delayed connector failure");
        root.Failure = failure;
        try
        {
            var factory = new RecordingFactory(root, skipDuplicates: false);
            await using (var stream = new MemoryStream(ReplaceResourceFragment(bytes, fragment), false))
            {
                Load(root, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(root.Calls.Count).IsEqualTo(0);
            var error = await Assert.That(() => _ = root[ResourceKey]).Throws<System.Windows.Markup.XamlParseException>();
            await Assert.That(ReferenceEquals(error!.InnerException, failure)).IsTrue();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(root.Calls.Count).IsEqualTo(1);
            await Assert.That(root.Calls[0].Id).IsEqualTo(FirstId);
            await Assert.That(root.Calls[0].Count).IsEqualTo(1);
            await Assert.That(root.Calls[0].Label).IsEqualTo(ResourceKey);
            await Assert.That(root.CountAtCallback).IsEqualTo(0);
            await Assert.That(root.Parent).IsNotNull();
            await Assert.That(root.Parent!.OriginalChildren.Count).IsEqualTo(0);
            await Assert.That(root.Calls[0].Target).IsTypeOf<DeferrableContentBridgeIntegrationPopulatedItem>();
            var item = (DeferrableContentBridgeIntegrationPopulatedItem)root.Calls[0].Target;
            await Assert.That(item.AddCalls).IsEqualTo(1);
            await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        }
        finally
        {
            root.Failure = null;
        }
    }

    /// <summary>Checks callback order and the target state at dispatch time.</summary>
    /// <param name="root">The connector receiving callbacks.</param>
    /// <param name="expectedCalls">The expected number of callbacks.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckCallbacks(ConnectorRoot root, int expectedCalls)
    {
        await Assert.That(root.Calls.Count).IsEqualTo(expectedCalls);
        await Assert.That(root.Calls[0].Id).IsEqualTo(SecondId);
        await Assert.That(root.Calls[0].Count).IsEqualTo(1);
        await Assert.That(root.Calls[0].Label).IsEqualTo(ResourceKey);
        if (expectedCalls == 1)
        {
            return;
        }

        await Assert.That(root.Calls[1].Id).IsEqualTo(FirstId);
        await Assert.That(root.Calls[1].Count).IsEqualTo(1);
        await Assert.That(root.Calls[1].Label).IsEqualTo(ResourceKey);
        await Assert.That(ReferenceEquals(root.Calls[0].Target, root.Calls[1].Target)).IsTrue();
    }

    /// <summary>Checks that the nested item ends its implicit Items member before the connection.</summary>
    /// <param name="nodes">The translated node observations.</param>
    /// <param name="connection">The delayed ConnectionId member index.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertItemsClosedBeforeConnection(List<Node> nodes, int connection)
    {
        var item = nodes.FindIndex(static node => node.Kind == XamlNodeType.StartObject
            && node.Type == typeof(DeferrableContentBridgeIntegrationPopulatedItem));
        await Assert.That(item >= 0).IsTrue();
        var items = nodes.FindIndex(item + 1, static node => ReferenceEquals(node.Member, XamlLanguage.Items));
        var child = nodes.FindIndex(items + 1, static node => node.Kind == XamlNodeType.StartObject);
        var childEnd = nodes.FindIndex(child + 1, static node => node.Kind == XamlNodeType.EndObject);
        await Assert.That(items > item).IsTrue();
        await Assert.That(child > items).IsTrue();
        await Assert.That(nodes[childEnd + 1].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(connection > childEnd + 1).IsTrue();
    }

    /// <summary>Finds the connection directive starts.</summary>
    /// <param name="nodes">The translated nodes.</param>
    /// <returns>The directive indices.</returns>
    private static List<int> FindConnections(List<Node> nodes)
    {
        List<int> result = [];
        for (var index = 0; index < nodes.Count; index++)
        {
            if (nodes[index].Kind == XamlNodeType.StartMember && ReferenceEquals(nodes[index].Member, XamlLanguage.ConnectionId))
            {
                result.Add(index);
            }
        }

        return result;
    }

    /// <summary>Reads the authenticated SDK fixture from the related test.</summary>
    /// <returns>The original compiled dictionary bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationPopulatedItemsTests).GetField("AfterFixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != FixtureHash)
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Extracts the exact serialized resource fragment.</summary>
    /// <returns>The bounded SDK fragment.</returns>
    private static byte[] GetResourceFragment()
    {
        var bytes = GetSdkFixture();
        var section = UniqueOffset(bytes, SectionMarker());
        const int sectionHeaderLength = 5;
        const int keyLength = 10;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1)) - keyLength;
        return bytes.AsSpan(section + sectionHeaderLength + keyLength, length).ToArray();
    }

    /// <summary>Inserts one or more ConnectionId records.</summary>
    /// <param name="ids">The ordered connection identifiers.</param>
    /// <returns>The binary records.</returns>
    private static byte[] Connection(params int[] ids)
    {
        var bytes = new byte[ids.Length * ConnectionRecordLength];
        for (var index = 0; index < ids.Length; index++)
        {
            var start = index * ConnectionRecordLength;
            bytes[start] = ConnectionRecord;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(start + 1), ids[index]);
        }

        return bytes;
    }

    /// <summary>Inserts a full line record immediately before the inner item end.</summary>
    /// <param name="fragment">The bounded fragment.</param>
    /// <returns>The adjusted fragment.</returns>
    private static byte[] InsertBeforeElementEnd(byte[] fragment)
    {
        var marker = Convert.FromHexString("35070000008500000004");
        var offset = UniqueOffset(fragment, marker) + marker.Length - 1;
        byte[] line = new byte[1 + sizeof(int) + sizeof(int)];
        line[0] = LineRecord;
        BinaryPrimitives.WriteInt32LittleEndian(line.AsSpan(1), EndLine);
        BinaryPrimitives.WriteInt32LittleEndian(line.AsSpan(1 + sizeof(int)), EndPosition);
        return InsertAt(fragment, offset, line);
    }

    /// <summary>Inserts bytes immediately after a unique marker.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <param name="marker">The unique marker.</param>
    /// <param name="value">The inserted records.</param>
    /// <returns>The adjusted bytes.</returns>
    private static byte[] InsertAfter(byte[] bytes, byte[] marker, byte[] value) =>
        InsertAt(bytes, UniqueOffset(bytes, marker) + marker.Length, value);

    /// <summary>Inserts bytes immediately before a unique marker.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <param name="marker">The unique marker.</param>
    /// <param name="value">The inserted records.</param>
    /// <returns>The adjusted bytes.</returns>
    private static byte[] InsertBefore(byte[] bytes, byte[] marker, byte[] value) =>
        InsertAt(bytes, UniqueOffset(bytes, marker), value);

    /// <summary>Inserts bytes at one bounded position.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <param name="offset">The insertion position.</param>
    /// <param name="value">The inserted records.</param>
    /// <returns>The adjusted bytes.</returns>
    private static byte[] InsertAt(byte[] bytes, int offset, byte[] value)
    {
        var result = new byte[bytes.Length + value.Length];
        bytes.AsSpan(0, offset).CopyTo(result);
        value.CopyTo(result.AsSpan(offset));
        bytes.AsSpan(offset).CopyTo(result.AsSpan(offset + value.Length));
        return result;
    }

    /// <summary>Replaces the single resource fragment and adjusts its containing section length.</summary>
    /// <param name="bytes">The original SDK document.</param>
    /// <param name="fragment">The replacement resource.</param>
    /// <returns>The adjusted compiled document.</returns>
    private static byte[] ReplaceResourceFragment(byte[] bytes, byte[] fragment)
    {
        var section = UniqueOffset(bytes, SectionMarker());
        const int sectionHeaderLength = 5;
        const int keyLength = 10;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        var start = section + sectionHeaderLength + keyLength;
        var end = section + sectionHeaderLength + length;
        var result = new byte[bytes.Length - (end - start) + fragment.Length];
        bytes.AsSpan(0, start).CopyTo(result);
        fragment.CopyTo(result.AsSpan(start));
        bytes.AsSpan(end).CopyTo(result.AsSpan(start + fragment.Length));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + 1), keyLength + fragment.Length);
        return result;
    }

    /// <summary>Finds one authenticated unique record marker.</summary>
    /// <param name="bytes">The bytes to inspect.</param>
    /// <param name="marker">The expected marker.</param>
    /// <returns>The marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK marker changed.");
        }

        return offset;
    }

    /// <summary>Returns the SDK deferred-section marker.</summary>
    /// <returns>The marker bytes.</returns>
    private static byte[] SectionMarker() => Convert.FromHexString("257900000026090000000000000000");

    /// <summary>Returns the SDK inner-node marker.</summary>
    /// <returns>The marker bytes.</returns>
    private static byte[] ChildMarker() => Convert.FromHexString("03020000350600000006000000240B010005666972737499FD363C00000004");

    /// <summary>Returns the SDK following scalar-property marker.</summary>
    /// <returns>The marker bytes.</returns>
    private static byte[] PropertyMarker() => Convert.FromHexString("240B020005616674657299FD");

    /// <summary>Loads a dictionary with a supplied connector-aware writer factory.</summary>
    /// <param name="root">The actual component root.</param>
    /// <param name="stream">The compiled dictionary.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ConnectorRoot root, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [root, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Provides SDK metadata to bounded synthetic fragment translations.</summary>
    private sealed class FragmentHarness : IDisposable
    {
        /// <summary>The original SDK stream.</summary>
        private readonly MemoryStream _stream;

        /// <summary>The original SDK binary reader.</summary>
        private readonly BinaryReader _binary;

        /// <summary>The SDK document reader.</summary>
        private readonly object _document;

        /// <summary>The SDK document reader type.</summary>
        private readonly Type _type;

        /// <summary>Initializes a new instance of the <see cref="FragmentHarness"/> class.</summary>
        public FragmentHarness()
        {
            _type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
            _stream = new(GetSdkFixture(), false);
            _binary = new(_stream, Encoding.UTF8, true);
            _document = Activator.CreateInstance(_type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), _binary], null)!;
            _ = _type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_document, null);
        }

        /// <summary>Translates a bounded synthetic resource without constructing its objects.</summary>
        /// <param name="fragment">The BAML fragment.</param>
        /// <returns>The raw nodes and their current coordinates.</returns>
        public List<Node> Translate(byte[] fragment)
        {
            using var stream = new MemoryStream(fragment, false);
            var parser = _type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_document, [stream])!;
            var translated = (XamlNodeList)_type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
            List<Node> result = [];
            using var reader = translated.GetReader();
            var line = (IXamlLineInfo)reader;
            while (reader.Read())
            {
                result.Add(new(reader.NodeType, reader.Type?.UnderlyingType, reader.Member, reader.Value, line.LineNumber, line.LinePosition));
            }

            return result;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _binary.Dispose();
            _stream.Dispose();
        }
    }

    /// <summary>A resource root recording component-connector callbacks.</summary>
    private sealed class ConnectorRoot : ResourceDictionary, IComponentConnector
    {
        /// <summary>Gets the callback observations.</summary>
        internal List<Callback> Calls { get; } = [];

        /// <summary>Gets or sets the optional callback failure.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the parent observed during writer initialization.</summary>
        internal DeferrableContentBridgeIntegrationPopulatedParent? Parent { get; set; }

        /// <summary>Gets the outer collection count observed during the last callback.</summary>
        internal int CountAtCallback { get; private set; }

        /// <inheritdoc/>
        public void InitializeComponent()
        {
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target)
        {
            var item = (DeferrableContentBridgeIntegrationPopulatedItem)target;
            Calls.Add(new(connectionId, target, item.Count, item.Label));
            CountAtCallback = Parent?.OriginalChildren.Count ?? -1;
            if (Failure is null)
            {
                return;
            }

            throw Failure;
        }
    }

    /// <summary>Creates real writers with the actual captured component root.</summary>
    /// <param name="root">The root receiving callbacks.</param>
    /// <param name="skipDuplicates">Whether duplicate checks are disabled.</param>
    private sealed class RecordingFactory(ConnectorRoot root, bool skipDuplicates) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new() { SkipDuplicatePropertyCheck = skipDuplicates };

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferrableContentBridgeIntegrationPopulatedParent parent)
                {
                    root.Parent = parent;
                }

                previous?.Invoke(sender, args);
            };
            var writer = new XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
            _ = typeof(XamlObjectWriter).GetMethod("SetRootObjectContext", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(writer, [root]);
            return writer;
        }
    }

    /// <summary>Records a connector call and its target state.</summary>
    /// <param name="Id">The connection identifier.</param>
    /// <param name="Target">The actual object passed to the connector.</param>
    /// <param name="Count">The nested item count at callback.</param>
    /// <param name="Label">The item label at callback.</param>
    private sealed record Callback(int Id, object Target, int Count, string? Label);

    /// <summary>Records one translated node and its source coordinates.</summary>
    /// <param name="Kind">The node kind.</param>
    /// <param name="Type">The CLR type when present.</param>
    /// <param name="Member">The member when present.</param>
    /// <param name="Value">The value when present.</param>
    /// <param name="Line">The line number.</param>
    /// <param name="Position">The line position.</param>
    private sealed record Node(XamlNodeType Kind, Type? Type, XamlMember? Member, object? Value, int Line, int Position);
}
