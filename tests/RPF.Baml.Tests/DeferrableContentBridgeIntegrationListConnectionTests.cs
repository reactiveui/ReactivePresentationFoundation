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

/// <summary>Checks delayed ConnectionId records in an explicit list property.</summary>
/// <remarks>These bounded protocol fragments reuse authenticated WPF SDK metadata; expectations are source-derived.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationListConnectionTests
{
    /// <summary>The original SDK metadata fixture hash.</summary>
    private const string FixtureHash = "97129499c4c8f2e708acdaa77c2b52845c3b9e9a99b3215eb121ed2a5a43642d";

    /// <summary>The shared SDK resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The first pending owner identifier.</summary>
    private const int FirstId = 17;

    /// <summary>The second pending owner identifier.</summary>
    private const int SecondId = 23;

    /// <summary>The immediate child identifier.</summary>
    private const int ChildId = 31;

    /// <summary>The sentinel clearing the pending owner identifier.</summary>
    private const int ClearId = -1;

    /// <summary>The source line injected before the owner's end.</summary>
    private const int EndLine = 80;

    /// <summary>The source position injected before the owner's end.</summary>
    private const int EndPosition = 7;

    /// <summary>The number of outer items in the protocol fixture.</summary>
    private const int ItemCount = 2;

    /// <summary>The preceding GetObject-end offset before the owner directive.</summary>
    private const int GetObjectEndOffset = 2;

    /// <summary>The preceding Items-end offset before the owner directive.</summary>
    private const int ItemsEndOffset = 3;

    /// <summary>The SDK parent type identifier.</summary>
    private const short ParentTypeId = 0;

    /// <summary>The SDK collection-valued item type identifier.</summary>
    private const short ItemTypeId = 1;

    /// <summary>The SDK node type identifier.</summary>
    private const short NodeTypeId = 2;

    /// <summary>The SDK outer collection member identifier.</summary>
    private const short ChildrenMemberId = 0;

    /// <summary>The SDK explicit Detail member identifier.</summary>
    private const short DetailMemberId = 2;

    /// <summary>The serialized start-object record.</summary>
    private const byte ElementStart = 3;

    /// <summary>The serialized end-object record.</summary>
    private const byte ElementEnd = 4;

    /// <summary>The serialized complex-property start record.</summary>
    private const byte ComplexStart = 7;

    /// <summary>The serialized complex-property end record.</summary>
    private const byte ComplexEnd = 8;

    /// <summary>The serialized list-property start record.</summary>
    private const byte ListStart = 11;

    /// <summary>The serialized list-property end record.</summary>
    private const byte ListEnd = 12;

    /// <summary>The serialized connection identifier record.</summary>
    private const byte ConnectionRecord = 45;

    /// <summary>The serialized complete line record.</summary>
    private const byte LineRecord = 53;

    /// <summary>Delays the last owner ID until the explicit list closes and the owner ends.</summary>
    /// <param name="lastId">The second pending owner identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SecondId)]
    [Arguments(ClearId)]
    [Arguments(-2)]
    public async Task OwnerConnectionFollowsListAndKeepsChildConnectionImmediateAsync(int lastId)
    {
        using var harness = new FragmentHarness();
        var nodes = harness.Translate(BuildFragment(lastId));
        var connections = FindConnections(nodes);
        var expected = lastId == ClearId ? 1 : ItemCount;
        await Assert.That(connections.Count).IsEqualTo(expected);
        await Assert.That(nodes[connections[0] + 1].Value).IsEqualTo(ChildId);
        if (lastId == ClearId)
        {
            return;
        }

        var owner = connections[1];
        await Assert.That(nodes[owner + 1].Value).IsEqualTo(lastId);
        await Assert.That(nodes[owner].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[owner].Position).IsEqualTo(EndPosition);
        await Assert.That(nodes[owner - 1].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[owner - GetObjectEndOffset].Kind).IsEqualTo(XamlNodeType.EndObject);
        await Assert.That(nodes[owner - ItemsEndOffset].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[owner + 1].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[owner + 1].Position).IsEqualTo(EndPosition);
    }

    /// <summary>Delays a complex-property owner's last ID while preserving its child's immediate ID.</summary>
    /// <param name="lastId">The second pending owner identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SecondId)]
    [Arguments(ClearId)]
    public async Task ComplexPropertyDelaysOwnerConnectionUntilOwnerEndAsync(int lastId)
    {
        using var harness = new FragmentHarness();
        var nodes = harness.Translate(BuildComplexFragment(lastId));
        var connections = FindConnections(nodes);
        var expected = lastId == ClearId ? 1 : ItemCount;
        await Assert.That(connections.Count).IsEqualTo(expected);
        await Assert.That(nodes[connections[0] + 1].Value).IsEqualTo(ChildId);
        if (lastId == ClearId)
        {
            return;
        }

        var owner = connections[1];
        await Assert.That(nodes[owner + 1].Value).IsEqualTo(lastId);
        await Assert.That(nodes[owner - 1].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[owner].Line).IsEqualTo(EndLine);
        await Assert.That(nodes[owner].Position).IsEqualTo(EndPosition);
    }

    /// <summary>Flushes independent nested and outer pending identifiers in inner-to-outer order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedAndOuterPendingConnectionsRemainIndependentAsync()
    {
        using var harness = new FragmentHarness();
        var fragment = BuildNestedPendingFragment();
        var nodes = harness.Translate(fragment);
        var connections = FindConnections(nodes);
        await Assert.That(connections.Count).IsEqualTo(ItemCount);
        var inner = connections[0];
        var outer = connections[1];
        await Assert.That(nodes[inner + 1].Value).IsEqualTo(ChildId);
        await Assert.That(nodes[outer + 1].Value).IsEqualTo(FirstId);
        await Assert.That(nodes[inner - 1].Kind).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[outer - 1].Kind).IsEqualTo(XamlNodeType.EndMember);
        var root = new ConnectorRoot();
        var factory = new RecordingFactory(root);
        await using (var stream = new MemoryStream(ReplaceFirstResource(GetSdkFixture(), fragment), false))
        {
            Load(root, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(root.Calls.Count).IsEqualTo(0);
        var result = (DeferrableContentBridgeIntegrationComplexAfterParent)root[SharedKey]!;
        await Assert.That(root.Calls.Count).IsEqualTo(ItemCount);
        await Assert.That(root.Calls[0].Id).IsEqualTo(ChildId);
        await Assert.That(root.Calls[1].Id).IsEqualTo(FirstId);
        await Assert.That(result.OriginalChildren.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(root.Calls[0].Target, result.OriginalChildren[0])).IsTrue();
        await Assert.That(ReferenceEquals(root.Calls[1].Target, result)).IsTrue();
        await Assert.That(result.OriginalChildren[0].AddCalls).IsEqualTo(1);
        await Assert.That(root.Calls[1].OuterCount).IsEqualTo(1);
    }

    /// <summary>Rejects a truncated explicit-member ID after an earlier pending ID was read.</summary>
    /// <param name="payloadLength">The number of bytes available in the second ID.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task TruncatedReplacementConnectionThrowsEndOfStreamAsync(int payloadLength)
    {
        using var harness = new FragmentHarness();
        await using var stream = new MemoryStream();
        await using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElement(writer, ParentTypeId);
        writer.Write(ListStart);
        writer.Write(ChildrenMemberId);
        WriteConnection(writer, FirstId);
        writer.Write(ConnectionRecord);
        for (var index = 0; index < payloadLength; index++)
        {
            writer.Write((byte)0);
        }

        var error = await Assert.That(() => harness.Translate(stream.ToArray())).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<EndOfStreamException>();
    }

    /// <summary>Dispatches the immediate child and delayed owner IDs to their respective actual targets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConnectorReceivesChildBeforePopulatedOwnerAsync()
    {
        var root = new ConnectorRoot();
        var factory = new RecordingFactory(root);
        await using (var stream = new MemoryStream(ReplaceFirstResource(GetSdkFixture(), BuildFragment(SecondId)), false))
        {
            Load(root, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(root.Calls.Count).IsEqualTo(0);
        var result = (DeferrableContentBridgeIntegrationComplexAfterParent)root[SharedKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(root.Calls.Count).IsEqualTo(ItemCount);
        await Assert.That(root.Calls[0].Id).IsEqualTo(ChildId);
        await Assert.That(root.Calls[1].Id).IsEqualTo(SecondId);
        await Assert.That(result.OriginalChildren.Count).IsEqualTo(ItemCount);
        await Assert.That(ReferenceEquals(root.Calls[0].Target, result.OriginalChildren[0])).IsTrue();
        await Assert.That(ReferenceEquals(root.Calls[1].Target, result)).IsTrue();
        await Assert.That(root.Calls[1].OuterCount).IsEqualTo(ItemCount);
    }

    /// <summary>A throwing owner connector observes the closed, populated list before resource publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingOwnerConnectionPreservesCallbackFailureAsync()
    {
        var root = new ConnectorRoot();
        var failure = new InvalidOperationException("owner connector failure");
        root.Failure = failure;
        try
        {
            var factory = new RecordingFactory(root);
            await using (var stream = new MemoryStream(ReplaceFirstResource(GetSdkFixture(), BuildFragment(SecondId)), false))
            {
                Load(root, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            var error = await Assert.That(() => _ = root[SharedKey]).Throws<System.Windows.Markup.XamlParseException>();
            await Assert.That(ReferenceEquals(error!.InnerException, failure)).IsTrue();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(root.Calls.Count).IsEqualTo(ItemCount);
            await Assert.That(root.Calls[0].Id).IsEqualTo(ChildId);
            await Assert.That(root.Calls[1].Id).IsEqualTo(SecondId);
            await Assert.That(root.Calls[1].Target).IsTypeOf<DeferrableContentBridgeIntegrationComplexAfterParent>();
            await Assert.That(root.Calls[1].OuterCount).IsEqualTo(ItemCount);
        }
        finally
        {
            root.Failure = null;
        }
    }

    /// <summary>Constructs a bounded explicit-list fragment using the SDK type/member identifiers.</summary>
    /// <param name="lastId">The last pending owner identifier.</param>
    /// <returns>The synthetic fragment bytes.</returns>
    private static byte[] BuildFragment(int lastId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElement(writer, ParentTypeId);
        writer.Write(ListStart);
        writer.Write(ChildrenMemberId);
        WriteConnection(writer, FirstId);
        WriteElement(writer, ItemTypeId);
        WriteConnection(writer, ChildId);
        writer.Write(ElementEnd);
        WriteConnection(writer, lastId);
        WriteElement(writer, ItemTypeId);
        writer.Write(ElementEnd);
        writer.Write(ListEnd);
        writer.Write(LineRecord);
        writer.Write(EndLine);
        writer.Write(EndPosition);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Constructs a bounded complex-property fragment from the SDK metadata identifiers.</summary>
    /// <param name="lastId">The last pending owner identifier.</param>
    /// <returns>The synthetic fragment bytes.</returns>
    private static byte[] BuildComplexFragment(int lastId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElement(writer, ItemTypeId);
        writer.Write(ComplexStart);
        writer.Write(DetailMemberId);
        WriteConnection(writer, FirstId);
        WriteElement(writer, NodeTypeId);
        WriteConnection(writer, ChildId);
        writer.Write(ElementEnd);
        WriteConnection(writer, lastId);
        writer.Write(ComplexEnd);
        writer.Write(LineRecord);
        writer.Write(EndLine);
        writer.Write(EndPosition);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Constructs a fragment with pending IDs on nested and outer collection frames.</summary>
    /// <returns>The synthetic fragment bytes.</returns>
    private static byte[] BuildNestedPendingFragment()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElement(writer, ParentTypeId);
        writer.Write(ListStart);
        writer.Write(ChildrenMemberId);
        WriteConnection(writer, FirstId);
        WriteElement(writer, ItemTypeId);
        WriteElement(writer, NodeTypeId);
        writer.Write(ElementEnd);
        WriteConnection(writer, ChildId);
        writer.Write(ElementEnd);
        writer.Write(ListEnd);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Writes one SDK type-table element start.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="typeId">The SDK type identifier.</param>
    private static void WriteElement(BinaryWriter writer, short typeId)
    {
        writer.Write(ElementStart);
        writer.Write(typeId);
        writer.Write((byte)0);
    }

    /// <summary>Writes one ConnectionId record.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="id">The connection identifier.</param>
    private static void WriteConnection(BinaryWriter writer, int id)
    {
        writer.Write(ConnectionRecord);
        writer.Write(id);
    }

    /// <summary>Finds the ConnectionId directive starts.</summary>
    /// <param name="nodes">The translated node observations.</param>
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

    /// <summary>Obtains the authenticated SDK document from the related tests.</summary>
    /// <returns>The original compiled bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationComplexAfterItemsTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != FixtureHash)
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Replaces the first deferred value and adjusts the second key and section length.</summary>
    /// <param name="bytes">The original SDK document.</param>
    /// <param name="fragment">The replacement resource.</param>
    /// <returns>The synthetic compiled document.</returns>
    private static byte[] ReplaceFirstResource(byte[] bytes, byte[] fragment)
    {
        var marker = Convert.FromHexString("25800100002609000000000000000026090100B60000000001");
        var section = bytes.AsSpan().IndexOf(marker);
        if (section < 0 || bytes.AsSpan(section + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK section changed.");
        }

        const int firstValueOffset = 25;
        const int secondKeyOffset = 19;
        var sectionLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        var oldLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        var start = section + firstValueOffset;
        var delta = fragment.Length - oldLength;
        var result = new byte[bytes.Length + delta];
        bytes.AsSpan(0, start).CopyTo(result);
        fragment.CopyTo(result.AsSpan(start));
        bytes.AsSpan(start + oldLength).CopyTo(result.AsSpan(start + fragment.Length));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + 1), sectionLength + delta);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + secondKeyOffset), fragment.Length);
        return result;
    }

    /// <summary>Loads a compiled dictionary through the supplied writer boundary.</summary>
    /// <param name="root">The receiving component root.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ConnectorRoot root, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [root, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Provides SDK metadata to bounded synthetic fragment readers.</summary>
    private sealed class FragmentHarness : IDisposable
    {
        /// <summary>The SDK stream.</summary>
        private readonly MemoryStream _stream;

        /// <summary>The SDK binary reader.</summary>
        private readonly BinaryReader _binary;

        /// <summary>The original SDK document reader.</summary>
        private readonly object _document;

        /// <summary>The document reader type.</summary>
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

        /// <summary>Translates one fragment to raw XAML node observations.</summary>
        /// <param name="fragment">The bounded synthetic fragment.</param>
        /// <returns>The nodes and coordinates.</returns>
        public List<Node> Translate(byte[] fragment)
        {
            using var stream = new MemoryStream(fragment, false);
            var parser = _type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_document, [stream])!;
            var nodes = (XamlNodeList)_type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
            List<Node> result = [];
            using var reader = nodes.GetReader();
            var line = (IXamlLineInfo)reader;
            while (reader.Read())
            {
                result.Add(new(reader.NodeType, reader.Member, reader.Value, line.LineNumber, line.LinePosition));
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

    /// <summary>The actual component root recording connection callbacks.</summary>
    private sealed class ConnectorRoot : ResourceDictionary, IComponentConnector
    {
        /// <summary>Gets the ordered callback observations.</summary>
        internal List<Callback> Calls { get; } = [];

        /// <summary>Gets or sets the optional owner callback failure.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public void InitializeComponent()
        {
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target)
        {
            var outerCount = target is DeferrableContentBridgeIntegrationComplexAfterParent parent ? parent.OriginalChildren.Count : 0;
            Calls.Add(new(connectionId, target, outerCount));
            if (connectionId != SecondId || Failure is null)
            {
                return;
            }

            throw Failure;
        }
    }

    /// <summary>Creates deferred writers with the actual captured connector root.</summary>
    /// <param name="root">The component connector root.</param>
    private sealed class RecordingFactory(ConnectorRoot root) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the deferred writer count.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var writer = new XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
            _ = typeof(XamlObjectWriter).GetMethod("SetRootObjectContext", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(writer, [root]);
            return writer;
        }
    }

    /// <summary>Records a connection callback.</summary>
    /// <param name="Id">The identifier.</param>
    /// <param name="Target">The actual target object.</param>
    /// <param name="OuterCount">The owner list count, when the owner is the target.</param>
    private sealed record Callback(int Id, object Target, int OuterCount);

    /// <summary>Records one translated node and its line information.</summary>
    /// <param name="Kind">The node kind.</param>
    /// <param name="Member">The member, when present.</param>
    /// <param name="Value">The value, when present.</param>
    /// <param name="Line">The source line.</param>
    /// <param name="Position">The source position.</param>
    private sealed record Node(XamlNodeType Kind, XamlMember? Member, object? Value, int Line, int Position);
}
