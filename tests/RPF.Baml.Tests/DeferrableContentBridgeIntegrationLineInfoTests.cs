// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks compiled deferred-resource line records against pinned WPF source.</summary>
/// <remarks>
/// Line updates and element lookahead follow Baml2006Reader at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Protocol fragments and modified line
/// payloads use SDK fixture metadata; these are not native runtime receipts.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationLineInfoTests
{
    /// <summary>The hash of the original SDK-compiled dictionary.</summary>
    private const string FixtureHash = "03571d1a949b0ac7ebd5fa5210c62a35cdce7de796f8985682a911d168faf9b4";

    /// <summary>The shared resource key in the SDK fixture.</summary>
    private const string SharedKey = "shared";

    /// <summary>The serialized object-start record.</summary>
    private const byte ElementStart = 3;

    /// <summary>The serialized object-end record.</summary>
    private const byte ElementEnd = 4;

    /// <summary>The serialized complex-member start record.</summary>
    private const byte ComplexStart = 7;

    /// <summary>The serialized complex-member end record.</summary>
    private const byte ComplexEnd = 8;

    /// <summary>The serialized line-and-position record.</summary>
    private const byte LineAndPosition = 53;

    /// <summary>The serialized position-only record.</summary>
    private const byte LinePosition = 54;

    /// <summary>The SDK metadata identifier for the parent type.</summary>
    private const short ParentTypeId = 0;

    /// <summary>The SDK metadata identifier for the child type.</summary>
    private const short ChildTypeId = 1;

    /// <summary>The SDK metadata identifier for the collection member.</summary>
    private const short ChildrenMemberId = 0;

    /// <summary>The SDK metadata identifier for the scalar member.</summary>
    private const short LabelMemberId = 2;

    /// <summary>The first injected source line.</summary>
    private const int FirstLine = 41;

    /// <summary>The initial injected position.</summary>
    private const int FirstPosition = 13;

    /// <summary>The position before the child element.</summary>
    private const int PreamblePosition = 17;

    /// <summary>The child element source line.</summary>
    private const int ChildLine = 70;

    /// <summary>The child element source position.</summary>
    private const int ChildPosition = 5;

    /// <summary>The position after the child ends.</summary>
    private const int ClosingPosition = 9;

    /// <summary>The later independent fragment line.</summary>
    private const int OtherLine = 81;

    /// <summary>The later independent fragment position.</summary>
    private const int OtherPosition = 7;

    /// <summary>The mutated child setter position in the complete SDK fixture.</summary>
    private const int SetterPosition = 59;

    /// <summary>The number of nodes in a single empty object fragment.</summary>
    private const int SimpleNodeCount = 2;

    /// <summary>The largest incomplete full-line payload length.</summary>
    private const int FullLineTruncatedBytes = 7;

    /// <summary>The largest incomplete position-only payload length.</summary>
    private const int PositionTruncatedBytes = 3;

    /// <summary>The expected flat-fragment node count.</summary>
    private const int FlatNodeCount = 6;

    /// <summary>The expected nested-fragment node count.</summary>
    private const int NestedNodeCount = 10;

    /// <summary>Checks full and position-only updates around ordinary member nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DebugRecordsUpdateFollowingMemberNodesAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        using var harness = new FragmentHarness();
        var nodes = ReadLineNodes(harness.Translate(BuildFlatFragment()));
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        await Assert.That(nodes.Count).IsEqualTo(FlatNodeCount);
        await AssertLineNode(nodes[0], XamlNodeType.StartObject, FirstLine, PreamblePosition, null);
        await AssertLineNode(nodes[1], XamlNodeType.StartMember, FirstLine, PreamblePosition, nameof(DeferredFixture.WritableInterfaceParent.Label));
        await AssertLineNode(nodes[2], XamlNodeType.EndMember, FirstLine, PreamblePosition, null);
        await AssertLineNode(nodes[3], XamlNodeType.StartMember, ChildLine, ChildPosition, nameof(DeferredFixture.WritableInterfaceParent.Children));
        await AssertLineNode(nodes[4], XamlNodeType.EndMember, ChildLine, ClosingPosition, null);
        await AssertLineNode(nodes[5], XamlNodeType.EndObject, ChildLine, ClosingPosition, null);
    }

    /// <summary>The implicit list preamble precedes the child element's debug lookahead.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildLookaheadDoesNotRelabelImplicitListPreambleAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        using var harness = new FragmentHarness();
        var nodes = ReadLineNodes(harness.Translate(BuildNestedFragment(FirstLine, FirstPosition, ChildLine, ChildPosition)));
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        await Assert.That(nodes.Count).IsEqualTo(NestedNodeCount);
        await AssertLineNode(nodes[0], XamlNodeType.StartObject, FirstLine, FirstPosition, null);
        await AssertLineNode(nodes[1], XamlNodeType.StartMember, FirstLine, FirstPosition, nameof(DeferredFixture.WritableInterfaceParent.Children));
        await AssertLineNode(nodes[2], XamlNodeType.GetObject, FirstLine, FirstPosition, null);
        await AssertLineNode(nodes[3], XamlNodeType.StartMember, FirstLine, FirstPosition, XamlLanguage.Items.Name);
        await AssertLineNode(nodes[4], XamlNodeType.StartObject, ChildLine, ChildPosition, null);
        await AssertLineNode(nodes[5], XamlNodeType.EndObject, ChildLine, ChildPosition, null);
        await AssertLineNode(nodes[6], XamlNodeType.EndMember, ChildLine, ClosingPosition, null);
        await AssertLineNode(nodes[7], XamlNodeType.EndObject, ChildLine, ClosingPosition, null);
        await AssertLineNode(nodes[8], XamlNodeType.EndMember, ChildLine, ClosingPosition, null);
        await AssertLineNode(nodes[9], XamlNodeType.EndObject, ChildLine, ClosingPosition, null);
    }

    /// <summary>Each translated fragment honors its own explicit full line record.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFragmentLineRecordsDoNotReusePreviousCoordinatesAsync()
    {
        using var harness = new FragmentHarness();
        var first = ReadLineNodes(harness.Translate(BuildNestedFragment(FirstLine, FirstPosition, ChildLine, ChildPosition)));
        var second = ReadLineNodes(harness.Translate(BuildNestedFragment(OtherLine, OtherPosition, ChildLine, ChildPosition)));
        await Assert.That(first.Count).IsEqualTo(NestedNodeCount);
        await Assert.That(second.Count).IsEqualTo(NestedNodeCount);
        await AssertLineNode(first[0], XamlNodeType.StartObject, FirstLine, FirstPosition, null);
        await AssertLineNode(second[0], XamlNodeType.StartObject, OtherLine, OtherPosition, null);
        await AssertLineNode(second[2], XamlNodeType.GetObject, OtherLine, OtherPosition, null);
        await AssertLineNode(second[4], XamlNodeType.StartObject, ChildLine, ChildPosition, null);
    }

    /// <summary>A fresh fragment without line records exposes no line information.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FragmentWithoutDebugRecordsHasNoLineInfoAsync()
    {
        using var harness = new FragmentHarness();
        var nodes = ReadLineNodes(harness.Translate(BuildInitialPositionFragment(includePosition: false)));
        await Assert.That(nodes.Count).IsEqualTo(SimpleNodeCount);
        foreach (var node in nodes)
        {
            await Assert.That(node.HasLineInfo).IsFalse();
            await Assert.That(node.Line).IsEqualTo(0);
            await Assert.That(node.Position).IsEqualTo(0);
        }
    }

    /// <summary>A fresh raw reader retains a position-only record even when the line is zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialPositionOnlyRecordIsVisibleToRawReaderAsync()
    {
        using var harness = new FragmentHarness();
        var nodes = ReadLineNodes(harness.Translate(BuildInitialPositionFragment(includePosition: true)));
        await Assert.That(nodes.Count).IsEqualTo(SimpleNodeCount);
        await AssertLineNode(nodes[0], XamlNodeType.StartObject, 0, PreamblePosition, null);
        await AssertLineNode(nodes[1], XamlNodeType.EndObject, 0, PreamblePosition, null);
    }

    /// <summary>Rejects incomplete debug records before ordinary dispatch or element lookahead completes.</summary>
    /// <param name="lookahead">Whether the record follows an element header.</param>
    /// <param name="record">The debug record kind.</param>
    /// <param name="payloadLength">The truncated payload size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, LineAndPosition, 0)]
    [Arguments(false, LineAndPosition, FullLineTruncatedBytes)]
    [Arguments(false, LinePosition, 0)]
    [Arguments(false, LinePosition, PositionTruncatedBytes)]
    [Arguments(true, LineAndPosition, 0)]
    [Arguments(true, LineAndPosition, FullLineTruncatedBytes)]
    [Arguments(true, LinePosition, 0)]
    [Arguments(true, LinePosition, PositionTruncatedBytes)]
    public async Task TruncatedDebugRecordsFailWithinBoundedFragmentAsync(bool lookahead, byte record, int payloadLength)
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        using var harness = new FragmentHarness();
        var fragment = BuildTruncatedLineFragment(lookahead, record, payloadLength);
        var exception = await Assert.That(() => harness.Translate(fragment)).Throws<TargetInvocationException>();
        await Assert.That(exception!.InnerException).IsTypeOf<EndOfStreamException>();
        await Assert.That(exception.InnerException!.Message).IsEqualTo("Truncated BAML record.");
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
    }

    /// <summary>A deferred setter failure retains the child record's translated source location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredSetterFailureUsesChildLineAfterLazyPreflightAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        DeferredFixture.WritableListNode.LabelSetterCalls = 0;
        DeferredFixture.WritableListNode.ThrowLabelSetter = true;
        try
        {
            var bytes = GetSdkFixture();
            await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
            RewriteSdkLinePayloads(bytes);
            var dictionary = new DeferredFixture.DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(bytes, false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
            await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
            await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
            await Assert.That(DeferredFixture.WritableListNode.LabelSetterCalls).IsEqualTo(0);
            var exception = await Assert.That(() => dictionary[SharedKey]).Throws<System.Windows.Markup.XamlParseException>();
            await Assert.That(exception!.LineNumber).IsEqualTo(FirstLine);
            await Assert.That(exception.LinePosition).IsEqualTo(SetterPosition);
            await Assert.That(exception.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(exception.InnerException!.Message).IsEqualTo("compiled label setter failure");
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
            await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableListNode.LabelSetterCalls).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.WritableListNode.ThrowLabelSetter = false;
        }
    }

    /// <summary>Reads all translated nodes and their currently visible coordinates.</summary>
    /// <param name="nodes">The completed translated node list.</param>
    /// <returns>The node and line observations.</returns>
    private static List<LineNode> ReadLineNodes(XamlNodeList nodes)
    {
        List<LineNode> result = [];
        using var reader = nodes.GetReader();
        var line = (IXamlLineInfo)reader;
        while (reader.Read())
        {
            result.Add(new(reader.NodeType, reader.Member?.Name, line.HasLineInfo, line.LineNumber, line.LinePosition));
        }

        return result;
    }

    /// <summary>Checks one node and its source coordinates.</summary>
    /// <param name="node">The captured node.</param>
    /// <param name="kind">The expected node kind.</param>
    /// <param name="line">The expected source line.</param>
    /// <param name="position">The expected source position.</param>
    /// <param name="member">The expected member name, when applicable.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertLineNode(LineNode node, XamlNodeType kind, int line, int position, string? member)
    {
        await Assert.That(node.Kind).IsEqualTo(kind);
        await Assert.That(node.HasLineInfo).IsTrue();
        await Assert.That(node.Line).IsEqualTo(line);
        await Assert.That(node.Position).IsEqualTo(position);
        if (member is null)
        {
            return;
        }

        await Assert.That(node.Member).IsEqualTo(member);
    }

    /// <summary>Constructs a fresh object fragment with an optional initial position record.</summary>
    /// <param name="includePosition">Whether to write a position-only record.</param>
    /// <returns>The bounded synthetic fragment.</returns>
    private static byte[] BuildInitialPositionFragment(bool includePosition)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElementStart(writer, ParentTypeId);
        if (includePosition)
        {
            WritePosition(writer, PreamblePosition);
        }

        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Constructs a bounded fragment with an incomplete line record.</summary>
    /// <param name="lookahead">Whether the record follows an element header.</param>
    /// <param name="record">The debug record kind.</param>
    /// <param name="payloadLength">The number of available payload bytes.</param>
    /// <returns>The truncated synthetic fragment.</returns>
    private static byte[] BuildTruncatedLineFragment(bool lookahead, byte record, int payloadLength)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        if (lookahead)
        {
            WriteElementStart(writer, ParentTypeId);
        }

        writer.Write(record);
        for (var index = 0; index < payloadLength; index++)
        {
            writer.Write((byte)0);
        }

        return stream.ToArray();
    }

    /// <summary>Constructs a protocol fragment with scalar and empty collection members.</summary>
    /// <returns>The bounded synthetic fragment.</returns>
    private static byte[] BuildFlatFragment()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElementStart(writer, ParentTypeId);
        WriteFullLine(writer, FirstLine, FirstPosition);
        WritePosition(writer, PreamblePosition);
        WriteComplexStart(writer, LabelMemberId);
        writer.Write(ComplexEnd);
        WriteFullLine(writer, ChildLine, ChildPosition);
        WriteComplexStart(writer, ChildrenMemberId);
        WritePosition(writer, ClosingPosition);
        writer.Write(ComplexEnd);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Constructs a protocol fragment containing a retrieved list and child.</summary>
    /// <param name="rootLine">The parent source line.</param>
    /// <param name="rootPosition">The parent source position.</param>
    /// <param name="childLine">The child source line.</param>
    /// <param name="childPosition">The child source position.</param>
    /// <returns>The bounded synthetic fragment.</returns>
    private static byte[] BuildNestedFragment(int rootLine, int rootPosition, int childLine, int childPosition)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        WriteElementStart(writer, ParentTypeId);
        WriteFullLine(writer, rootLine, rootPosition);
        WriteComplexStart(writer, ChildrenMemberId);
        WriteElementStart(writer, ChildTypeId);
        WriteFullLine(writer, childLine, childPosition);
        writer.Write(ElementEnd);
        WritePosition(writer, ClosingPosition);
        writer.Write(ComplexEnd);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Writes a native element-start record.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="typeId">The SDK type identifier.</param>
    private static void WriteElementStart(BinaryWriter writer, short typeId)
    {
        writer.Write(ElementStart);
        writer.Write(typeId);
        writer.Write((byte)0);
    }

    /// <summary>Writes a native complex-member start record.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="memberId">The SDK member identifier.</param>
    private static void WriteComplexStart(BinaryWriter writer, short memberId)
    {
        writer.Write(ComplexStart);
        writer.Write(memberId);
    }

    /// <summary>Writes a native full line record.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="line">The source line.</param>
    /// <param name="position">The source position.</param>
    private static void WriteFullLine(BinaryWriter writer, int line, int position)
    {
        writer.Write(LineAndPosition);
        writer.Write(line);
        writer.Write(position);
    }

    /// <summary>Writes a native position-only record.</summary>
    /// <param name="writer">The binary writer.</param>
    /// <param name="position">The source position.</param>
    private static void WritePosition(BinaryWriter writer, int position)
    {
        writer.Write(LinePosition);
        writer.Write(position);
    }

    /// <summary>Reads the existing authenticated SDK fixture without changing its metadata.</summary>
    /// <returns>The original compiler output.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationWritableListInterfaceTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        return Convert.FromBase64String((string)field.GetRawConstantValue()!);
    }

    /// <summary>Changes only existing fixed-width debug payloads in the authenticated fixture.</summary>
    /// <param name="bytes">The original SDK fixture bytes.</param>
    private static void RewriteSdkLinePayloads(byte[] bytes)
    {
        var marker = Convert.FromHexString("030000003502000000020000000700003630000000030100003658000000");
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK line-record marker changed.");
        }

        const int fullLineOffset = 5;
        const int fullPositionOffset = 9;
        const int preamblePositionOffset = 17;
        const int childPositionOffset = 26;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + fullLineOffset), FirstLine);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + fullPositionOffset), FirstPosition);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + preamblePositionOffset), PreamblePosition);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + childPositionOffset), SetterPosition);
    }

    /// <summary>Loads a compiled fixture through the supplied writer-factory boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled SDK fixture.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Provides SDK metadata to independent synthetic fragment readers.</summary>
    private sealed class FragmentHarness : IDisposable
    {
        /// <summary>The owning SDK stream.</summary>
        private readonly MemoryStream _stream;

        /// <summary>The original document reader's binary reader.</summary>
        private readonly BinaryReader _binary;

        /// <summary>The original metadata-bearing document reader.</summary>
        private readonly object _document;

        /// <summary>The internal document reader type.</summary>
        private readonly Type _type;

        /// <summary>Initializes a new instance of the <see cref="FragmentHarness"/> class.</summary>
        public FragmentHarness()
        {
            _type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
            _stream = new(GetSdkFixture(), false);
            _binary = new(_stream, Encoding.UTF8, true);
            _document = Activator.CreateInstance(_type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DeferredFixture.DictionaryRoot(), _binary], null)!;
            _ = _type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_document, null);
        }

        /// <summary>Translates one bounded fragment without constructing its objects.</summary>
        /// <param name="bytes">The synthetic fragment bytes.</param>
        /// <returns>The completed XAML node list.</returns>
        public XamlNodeList Translate(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes, false);
            var parser = _type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_document, [stream])!;
            return (XamlNodeList)_type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _binary.Dispose();
            _stream.Dispose();
        }
    }

    /// <summary>Counts deferred writers while returning real object writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writer requests.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }

    /// <summary>Records one translated node's kind, member and line state.</summary>
    /// <param name="Kind">The node kind.</param>
    /// <param name="Member">The optional member name.</param>
    /// <param name="HasLineInfo">Whether the reader reports line data.</param>
    /// <param name="Line">The line number.</param>
    /// <param name="Position">The line position.</param>
    private sealed record LineNode(XamlNodeType Kind, string? Member, bool HasLineInfo, int Line, int Position);
}
