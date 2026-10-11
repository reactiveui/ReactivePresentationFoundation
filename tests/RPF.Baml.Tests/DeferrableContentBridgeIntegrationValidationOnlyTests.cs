// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks validation-only deferred-key preflight and later lazy reads.</summary>
/// <remarks>Authenticated WPF SDK metadata and labeled synthetic key edits exercise RPF preflight behavior.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationValidationOnlyTests
{
    /// <summary>The authenticated nested-object SDK fixture hash.</summary>
    private const string FixtureHash = "97129499c4c8f2e708acdaa77c2b52845c3b9e9a99b3215eb121ed2a5a43642d";

    /// <summary>The second key's offset within the bounded section.</summary>
    private const int SecondKeyOffset = 14;

    /// <summary>The length of the two fixed SDK key records.</summary>
    private const int KeyBytes = 20;

    /// <summary>The size of the serialized element header.</summary>
    private const int ElementHeaderBytes = 4;

    /// <summary>The size of a serialized full-line record.</summary>
    private const int FullLineBytes = 9;

    /// <summary>The number of object type callbacks for one complete SDK resource.</summary>
    private const int TypesPerResource = 5;

    /// <summary>The number of type callbacks across two aliased resources.</summary>
    private const int AliasedTypeCalls = 10;

    /// <summary>The number of callbacks through the second resource's root.</summary>
    private const int SecondRootCall = 6;

    /// <summary>The number of SDK keys.</summary>
    private const int KeyCount = 2;

    /// <summary>The first position-only line update.</summary>
    private const int InitialPosition = 5;

    /// <summary>Validation and later lazy reads decode every aliased key in schema order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AliasValidationAndLazyReadsPreserveCallbackOrderAsync()
    {
        DeferrableContentBridgeIntegrationComplexAfterParent.Constructions = 0;
        DeferrableContentBridgeIntegrationComplexAfterItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
        var section = GetSection();
        BinaryPrimitives.WriteInt32LittleEndian(section.AsSpan(SecondKeyOffset), 0);
        var schema = new RecordingSchema();
        using var harness = new FragmentHarness(schema);
        await Assert.That(harness.Validate(section)).IsTrue();
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        await Assert.That(schema.Calls.Count).IsEqualTo(AliasedTypeCalls);
        await AssertResourceCallbacks(schema.Calls, 0);
        await AssertResourceCallbacks(schema.Calls, TypesPerResource);
        var entries = harness.ReadKeys(section);
        await Assert.That(entries.Count).IsEqualTo(KeyCount);
        await Assert.That(schema.Calls.Count).IsEqualTo(AliasedTypeCalls);
        using var first = entries[0].Reader();
        using var second = entries[1].Reader();
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first!.Read()).IsTrue();
        await Assert.That(second!.Read()).IsTrue();
        await Assert.That(first.Type.UnderlyingType).IsEqualTo(typeof(DeferrableContentBridgeIntegrationComplexAfterParent));
        await Assert.That(second.Type.UnderlyingType).IsEqualTo(typeof(DeferrableContentBridgeIntegrationComplexAfterParent));
        await Assert.That(schema.Calls.Count).IsEqualTo(AliasedTypeCalls + AliasedTypeCalls);
        await AssertResourceCallbacks(schema.Calls, AliasedTypeCalls);
        await AssertResourceCallbacks(schema.Calls, AliasedTypeCalls + TypesPerResource);
    }

    /// <summary>Terminal keys skip validation and return no lazy reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalKeySkipsSchemaDecodeAsync()
    {
        var section = GetSection();
        BinaryPrimitives.WriteInt32LittleEndian(section.AsSpan(SecondKeyOffset), section.Length - KeyBytes);
        var schema = new RecordingSchema();
        using var harness = new FragmentHarness(schema);
        await Assert.That(harness.Validate(section)).IsTrue();
        await Assert.That(schema.Calls.Count).IsEqualTo(TypesPerResource);
        await AssertResourceCallbacks(schema.Calls, 0);
        var entries = harness.ReadKeys(section);
        await Assert.That(entries.Count).IsEqualTo(KeyCount);
        await Assert.That(entries[1].Reader()).IsNull();
        await Assert.That(schema.Calls.Count).IsEqualTo(TypesPerResource);
        using var first = entries[0].Reader();
        await Assert.That(first).IsNotNull();
        await Assert.That(schema.Calls.Count).IsEqualTo(AliasedTypeCalls);
    }

    /// <summary>Validation stops at the unsupported second resource after its schema callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedSecondResourceStopsValidationAsync()
    {
        var section = GetSection();
        var second = BinaryPrimitives.ReadInt32LittleEndian(section.AsSpan(SecondKeyOffset));
        section[KeyBytes + second + ElementHeaderBytes + FullLineBytes] = byte.MaxValue;
        var schema = new RecordingSchema();
        using var harness = new FragmentHarness(schema);
        await Assert.That(harness.Validate(section)).IsFalse();
        await Assert.That(schema.Calls.Count).IsEqualTo(SecondRootCall);
        await AssertResourceCallbacks(schema.Calls, 0);
        await Assert.That(schema.Calls[TypesPerResource]).IsEqualTo(typeof(DeferrableContentBridgeIntegrationComplexAfterParent));
        var entries = harness.ReadKeys(section);
        using var first = entries[0].Reader();
        await Assert.That(first).IsNotNull();
        await Assert.That(() => entries[1].Reader()).Throws<NotSupportedException>();
    }

    /// <summary>Validation propagates the exact schema failure at the requested callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SchemaFailurePropagatesWithOrderedCallbacksAsync()
    {
        var failure = new InvalidOperationException("validation schema failure");
        var schema = new RecordingSchema { ThrowOnCall = SecondRootCall, Failure = failure };
        using var harness = new FragmentHarness(schema);
        var error = await Assert.That(() => harness.Validate(GetSection())).Throws<TargetInvocationException>();
        await Assert.That(ReferenceEquals(error!.InnerException, failure)).IsTrue();
        await Assert.That(schema.Calls.Count).IsEqualTo(SecondRootCall);
        await AssertResourceCallbacks(schema.Calls, 0);
        await Assert.That(schema.Calls[TypesPerResource]).IsEqualTo(typeof(DeferrableContentBridgeIntegrationComplexAfterParent));
    }

    /// <summary>Validation does not seed the lazy reader's independent line state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreflightDoesNotSeedRetainedReaderLineStateAsync()
    {
        var schema = new RecordingSchema();
        using var harness = new FragmentHarness(schema);
        await Assert.That(harness.Validate(GetSection())).IsTrue();
        using var reader = harness.TranslateRetainedPositionOnly().GetReader();
        var line = (IXamlLineInfo)reader;
        await Assert.That(reader.Read()).IsTrue();
        await Assert.That(reader.NodeType).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(line.HasLineInfo).IsTrue();
        await Assert.That(line.LineNumber).IsEqualTo(0);
        await Assert.That(line.LinePosition).IsEqualTo(InitialPosition);
    }

    /// <summary>Checks the sequence of schema callbacks for one decoded SDK resource.</summary>
    /// <param name="calls">The observed types.</param>
    /// <param name="start">The first callback offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertResourceCallbacks(List<Type> calls, int start)
    {
        Type[] expected =
        [
            typeof(DeferrableContentBridgeIntegrationComplexAfterParent),
            typeof(DeferrableContentBridgeIntegrationComplexAfterItem),
            typeof(DeferrableContentBridgeIntegrationPopulatedNode),
            typeof(DeferrableContentBridgeIntegrationPopulatedNode),
            typeof(DeferrableContentBridgeIntegrationPopulatedNode)
        ];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(calls[start + index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Extracts the SDK deferred section with its two key records.</summary>
    /// <returns>The bounded compiled section.</returns>
    private static byte[] GetSection()
    {
        var bytes = GetSdkFixture();
        var marker = Convert.FromHexString("25800100002609000000000000000026090100B60000000001");
        var section = bytes.AsSpan().IndexOf(marker);
        if (section < 0 || bytes.AsSpan(section + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK section changed.");
        }

        var size = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        const int sectionHeaderSize = 5;
        return bytes.AsSpan(section + sectionHeaderSize, size).ToArray();
    }

    /// <summary>Obtains and verifies the original SDK dictionary.</summary>
    /// <returns>The original compiler output.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationComplexAfterItemsTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Records schema type requests and can throw on a selected request.</summary>
    private sealed class RecordingSchema : XamlSchemaContext
    {
        /// <summary>The ordinary WPF schema supplying actual types.</summary>
        private readonly XamlSchemaContext _inner = System.Windows.Markup.XamlReader.GetWpfSchemaContext();

        /// <summary>Gets the ordered callback types.</summary>
        internal List<Type> Calls { get; } = [];

        /// <summary>Gets or sets the one-based throwing callback number.</summary>
        internal int ThrowOnCall { get; set; }

        /// <summary>Gets or sets the exception to throw.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type)
        {
            Calls.Add(type);
            if (Calls.Count == ThrowOnCall)
            {
                throw Failure!;
            }

            return _inner.GetXamlType(type);
        }
    }

    /// <summary>Provides one isolated internal compiled fragment reader.</summary>
    private sealed class FragmentHarness : IDisposable
    {
        /// <summary>The serialized start-object record.</summary>
        private const byte ElementStart = 3;

        /// <summary>The serialized end-object record.</summary>
        private const byte ElementEnd = 4;

        /// <summary>The serialized position-only line record.</summary>
        private const byte PositionOnly = 54;

        /// <summary>The original SDK stream.</summary>
        private readonly MemoryStream _stream;

        /// <summary>The original SDK binary reader.</summary>
        private readonly BinaryReader _binary;

        /// <summary>The retained compiled fragment reader.</summary>
        private readonly object _provider;

        /// <summary>The retained compiled reader type.</summary>
        private readonly Type _providerType;

        /// <summary>Initializes a new instance of the <see cref="FragmentHarness"/> class.</summary>
        /// <param name="schema">The recording schema.</param>
        public FragmentHarness(RecordingSchema schema)
        {
            var documentType = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
            _stream = new(GetSdkFixture(), false);
            _binary = new(_stream, Encoding.UTF8, true);
            var document = Activator.CreateInstance(
                documentType,
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                [new DictionaryRoot(), _binary],
                null)!;
            _ = documentType.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
            _providerType = documentType.GetNestedType("CompiledFragmentReader", BindingFlags.NonPublic)!;
            _provider = Activator.CreateInstance(
                _providerType,
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                [document, schema],
                null)!;
        }

        /// <summary>Runs validation-only preflight.</summary>
        /// <param name="section">The bounded compiled section.</param>
        /// <returns>Whether validation accepted every resource.</returns>
        public bool Validate(byte[] section)
        {
            using var stream = new MemoryStream(section, false);
            return (bool)_providerType.GetMethod("TryValidateKeys", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_provider, [stream])!;
        }

        /// <summary>Reads keys and their lazy reader factories.</summary>
        /// <param name="section">The bounded compiled section.</param>
        /// <returns>The retained key and reader entries.</returns>
        public IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)> ReadKeys(byte[] section)
        {
            using var stream = new MemoryStream(section, false);
            return (IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)>)_providerType
                .GetMethod(nameof(ReadKeys), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_provider, [stream])!;
        }

        /// <summary>Translates a fresh position-only root through the retained-state path.</summary>
        /// <returns>The translated node list.</returns>
        public XamlNodeList TranslateRetainedPositionOnly()
        {
            byte[] fragment = [ElementStart, 0, 0, 0, PositionOnly, InitialPosition, 0, 0, 0, ElementEnd];
            return (XamlNodeList)_providerType.GetMethod("ReadNodesWithSharedLineState", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(_provider, [fragment])!;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _binary.Dispose();
            _stream.Dispose();
        }
    }
}
