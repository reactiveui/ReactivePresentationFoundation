// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks retained compiled-resource line state against pinned WPF reader source.</summary>
/// <remarks>These synthetic fragments and altered SDK records are source-derived tests, not native WPF receipts.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationRetainedLineTests
{
    /// <summary>The authenticated original SDK fixture hash.</summary>
    private const string FixtureHash = "03571d1a949b0ac7ebd5fa5210c62a35cdce7de796f8985682a911d168faf9b4";

    /// <summary>The first retained source line.</summary>
    private const int FirstLine = 41;

    /// <summary>The first retained source position.</summary>
    private const int FirstPosition = 13;

    /// <summary>The last position in the first resource.</summary>
    private const int LastPosition = 9;

    /// <summary>The initial position in the following resource.</summary>
    private const int NextPosition = 5;

    /// <summary>The node count of an empty object fragment.</summary>
    private const int SimpleNodeCount = 2;

    /// <summary>The byte count of a complete integer.</summary>
    private const int IntegerSize = 4;

    /// <summary>The serialized root element record.</summary>
    private const byte ElementStart = 3;

    /// <summary>The serialized end-element record.</summary>
    private const byte ElementEnd = 4;

    /// <summary>The serialized line-and-position record.</summary>
    private const byte FullLine = 53;

    /// <summary>The serialized position-only record.</summary>
    private const byte PositionOnly = 54;

    /// <summary>Line-less fragments emit no synthetic line node but preserve the retained line for a later fragment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineLessFragmentDoesNotEraseOrEmitRetainedLineAsync()
    {
        using var harness = new FragmentHarness();
        _ = harness.Translate(FullFragment());
        var withoutLine = ReadNodes(harness.Translate(SimpleFragment(false)));
        var next = ReadNodes(harness.Translate(SimpleFragment(true)));
        await Assert.That(withoutLine.Count).IsEqualTo(SimpleNodeCount);
        await Assert.That(next.Count).IsEqualTo(SimpleNodeCount);
        foreach (var node in withoutLine)
        {
            await Assert.That(node.HasLineInfo).IsFalse();
            await Assert.That(node.Line).IsEqualTo(0);
            await Assert.That(node.Position).IsEqualTo(0);
        }

        await AssertLine(next[0], FirstLine, NextPosition);
        await AssertLine(next[1], FirstLine, NextPosition);
    }

    /// <summary>Retained state follows translation order and belongs to each independent compiled reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReverseOrderAndIndependentReadersKeepTheirOwnStateAsync()
    {
        using var first = new FragmentHarness();
        using var second = new FragmentHarness();
        var initial = ReadNodes(first.Translate(SimpleFragment(true)));
        _ = first.Translate(FullFragment());
        var after = ReadNodes(first.Translate(SimpleFragment(true)));
        var independent = ReadNodes(second.Translate(SimpleFragment(true)));
        await AssertLine(initial[0], 0, NextPosition);
        await AssertLine(after[0], FirstLine, NextPosition);
        await AssertLine(independent[0], 0, NextPosition);
    }

    /// <summary>Preflighting the SDK value sections does not seed the retained reader's line state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreflightUsesIndependentLineStateAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        using var harness = new FragmentHarness();
        var fixture = GetSdkFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(fixture))).IsEqualTo(FixtureHash);
        var marker = Convert.FromHexString("259A0000002609000000000000000026090100430000000001");
        var offset = fixture.AsSpan().IndexOf(marker);
        await Assert.That(offset >= 0).IsTrue();
        var length = BinaryPrimitives.ReadInt32LittleEndian(fixture.AsSpan(offset + 1, IntegerSize));
        await using var section = new MemoryStream(fixture, offset + 1 + IntegerSize, length, false);
        await Assert.That(harness.Preflight(section)).IsTrue();
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        var next = ReadNodes(harness.Translate(SimpleFragment(true)));
        await AssertLine(next[0], 0, NextPosition);
    }

    /// <summary>Checks retained line state in a fresh RPF fragment parser after an incomplete position field.</summary>
    /// <remarks>WPF reads the line first; post-failure recovery across native parser instances is not asserted.</remarks>
    /// <param name="payloadLength">The bytes available for the full-line payload.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    public async Task TruncatedPositionPreservesAlreadyReadLineAsync(int payloadLength)
    {
        using var harness = new FragmentHarness();
        var exception = await Assert.That(() => harness.Translate(TruncatedFragment(payloadLength))).Throws<TargetInvocationException>();
        await Assert.That(exception!.InnerException).IsTypeOf<EndOfStreamException>();
        await Assert.That(exception.InnerException!.Message).IsEqualTo("Truncated BAML record.");
        var next = ReadNodes(harness.Translate(SimpleFragment(true)));
        await AssertLine(next[0], FirstLine, NextPosition);
    }

    /// <summary>Returns a completed fragment containing two explicit line updates.</summary>
    /// <returns>The bounded synthetic BAML resource.</returns>
    private static byte[] FullFragment()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(ElementStart);
        writer.Write((short)0);
        writer.Write((byte)0);
        writer.Write(FullLine);
        writer.Write(FirstLine);
        writer.Write(FirstPosition);
        writer.Write(PositionOnly);
        writer.Write(LastPosition);
        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Returns an empty fragment with an optional position-only record.</summary>
    /// <param name="withPosition">Whether the fragment declares a position.</param>
    /// <returns>The bounded synthetic BAML resource.</returns>
    private static byte[] SimpleFragment(bool withPosition)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(ElementStart);
        writer.Write((short)0);
        writer.Write((byte)0);
        if (withPosition)
        {
            writer.Write(PositionOnly);
            writer.Write(NextPosition);
        }

        writer.Write(ElementEnd);
        return stream.ToArray();
    }

    /// <summary>Returns a truncated full-line record after a complete line field.</summary>
    /// <param name="payloadLength">The bytes available in the record payload.</param>
    /// <returns>The bounded incomplete BAML resource.</returns>
    private static byte[] TruncatedFragment(int payloadLength)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(ElementStart);
        writer.Write((short)0);
        writer.Write((byte)0);
        writer.Write(FullLine);
        writer.Write(FirstLine);
        for (var index = IntegerSize; index < payloadLength; index++)
        {
            writer.Write((byte)0);
        }

        return stream.ToArray();
    }

    /// <summary>Reads node coordinates from the translated resource.</summary>
    /// <param name="nodes">The translated node list.</param>
    /// <returns>The individual node observations.</returns>
    private static List<LineNode> ReadNodes(XamlNodeList nodes)
    {
        List<LineNode> result = [];
        using var reader = nodes.GetReader();
        var line = (IXamlLineInfo)reader;
        while (reader.Read())
        {
            result.Add(new(reader.NodeType, line.HasLineInfo, line.LineNumber, line.LinePosition));
        }

        return result;
    }

    /// <summary>Checks one node's source coordinates.</summary>
    /// <param name="node">The captured node.</param>
    /// <param name="line">The expected line.</param>
    /// <param name="position">The expected position.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertLine(LineNode node, int line, int position)
    {
        await Assert.That(node.HasLineInfo).IsTrue();
        await Assert.That(node.Line).IsEqualTo(line);
        await Assert.That(node.Position).IsEqualTo(position);
    }

    /// <summary>Obtains the unchanged SDK-compiled dictionary bytes.</summary>
    /// <returns>The compiled BAML fixture.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationWritableListInterfaceTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        return Convert.FromBase64String((string)field.GetRawConstantValue()!);
    }

    /// <summary>Provides SDK metadata and one independent retained compiled reader.</summary>
    private sealed class FragmentHarness : IDisposable
    {
        /// <summary>The SDK fixture stream.</summary>
        private readonly MemoryStream _stream;

        /// <summary>The original document's binary reader.</summary>
        private readonly BinaryReader _binary;

        /// <summary>The retained compiled reader.</summary>
        private readonly object _provider;

        /// <summary>The retained compiled reader type.</summary>
        private readonly Type _providerType;

        /// <summary>Initializes a new instance of the <see cref="FragmentHarness"/> class.</summary>
        public FragmentHarness()
        {
            var documentType = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
            _stream = new(GetSdkFixture(), false);
            _binary = new(_stream, Encoding.UTF8, true);
            var document = Activator.CreateInstance(
                documentType,
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                [new DeferredFixture.DictionaryRoot(), _binary],
                null)!;
            _ = documentType.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
            _providerType = documentType.GetNestedType("CompiledFragmentReader", BindingFlags.NonPublic)!;
            _provider = Activator.CreateInstance(
                _providerType,
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                [document, System.Windows.Markup.XamlReader.GetWpfSchemaContext()],
                null)!;
        }

        /// <summary>Preflights a compiled key section.</summary>
        /// <param name="section">The compiled section.</param>
        /// <returns>Whether the section was accepted.</returns>
        public bool Preflight(Stream section)
        {
            object?[] arguments = [section, null];
            return (bool)_providerType.GetMethod("TryReadKeys", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_provider, arguments)!;
        }

        /// <summary>Translates one bounded fragment through the shared-state path.</summary>
        /// <param name="bytes">The serialized resource.</param>
        /// <returns>The translated XAML nodes.</returns>
        public XamlNodeList Translate(byte[] bytes) =>
            (XamlNodeList)_providerType.GetMethod("ReadNodesWithSharedLineState", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_provider, [bytes])!;

        /// <inheritdoc/>
        public void Dispose()
        {
            _binary.Dispose();
            _stream.Dispose();
        }
    }

    /// <summary>Records the raw reader's node and line information.</summary>
    /// <param name="Kind">The node kind.</param>
    /// <param name="HasLineInfo">Whether the fragment emitted line information.</param>
    /// <param name="Line">The current line.</param>
    /// <param name="Position">The current position.</param>
    private sealed record LineNode(XamlNodeType Kind, bool HasLineInfo, int Line, int Position);
}
