// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks existing-object replay using explicitly protocol-mutated SDK bytes.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationGetObjectTests
{
    /// <summary>The fixture resource key.</summary>
    private const string ResourceKey = "mixed";

    /// <summary>The compiled child label.</summary>
    private const string ChildLabel = "child";

    /// <summary>The repeated lookup count.</summary>
    private const int RepeatedLookups = 2;

    /// <summary>The native retrieval flag.</summary>
    private const int RetrievedFlag = 2;

    /// <summary>The combined retrieval and type-converter flags.</summary>
    private const int RetrievedConverterFlag = 3;

    /// <summary>The flags offset after an ElementStart marker.</summary>
    private const int ElementFlagOffset = 3;

    /// <summary>The shared-set offset in the key marker.</summary>
    private const int SharedSetOffset = 9;

    /// <summary>Preserves a preinitialized child for both native retrieval flags and sharing modes.</summary>
    /// <param name="flags">The native element flags.</param>
    /// <param name="writable">Whether the parent uses a writable CLR member rather than a read-only dependency property.</param>
    /// <param name="nonshared">Whether every lookup creates a new parent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, false, false)]
    [Arguments(3, false, false)]
    [Arguments(2, true, false)]
    [Arguments(3, true, false)]
    [Arguments(2, false, true)]
    [Arguments(3, true, true)]
    public async Task RetrievedChildPreservesIdentityAsync(int flags, bool writable, bool nonshared)
    {
        DeferredFixture.GetterParent.Reset();
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = FixtureStream(flags, writable, nonshared))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.GetterParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.GetterParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.GetterNode.Constructions).IsEqualTo(0);
        var first = dictionary[ResourceKey]!;
        var second = dictionary[ResourceKey]!;
        var child = writable
            ? ((DeferredFixture.SetterParent)first).OriginalChild
            : ((DeferredFixture.GetterParent)first).OriginalChild;
        await Assert.That(child.Label).IsEqualTo(ChildLabel);
        await Assert.That(DeferredFixture.GetterParent.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.GetterNode.Constructions).IsEqualTo(nonshared ? RepeatedLookups : 1);
        var expectedGetterCalls = nonshared ? RepeatedLookups : 1;
        await Assert.That(DeferredFixture.GetterParent.GetterCalls).IsEqualTo(writable ? expectedGetterCalls : 0);
        await Assert.That(factory.Writers).IsEqualTo(nonshared ? RepeatedLookups : 1);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(writable ? ((DeferredFixture.SetterParent)first).Label : ((DeferredFixture.GetterParent)first).Label).IsEqualTo("after");
    }

    /// <summary>Defers a null getter failure until the actual value is requested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullGetterFailsOnlyAtLookupAsync()
    {
        DeferredFixture.GetterParent.Reset();
        DeferredFixture.GetterParent.ReturnNull = true;
        try
        {
            var dictionary = new DeferredFixture.DictionaryRoot();
            await using var stream = FixtureStream(RetrievedFlag, true, false);
            Load(dictionary, stream, new RecordingFactory());
            await Assert.That(DeferredFixture.GetterParent.GetterCalls).IsEqualTo(0);
            await Assert.That(() => dictionary[ResourceKey]).Throws<Exception>();
            await Assert.That(DeferredFixture.GetterParent.GetterCalls).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.GetterParent.Reset();
        }
    }

    /// <summary>Keeps an inflating resource unavailable to recursive lookup from its getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterReentryDoesNotConstructAnotherParentAsync()
    {
        DeferredFixture.GetterParent.Reset();
        var dictionary = new DeferredFixture.DictionaryRoot();
        object? nested = new();
        DeferredFixture.GetterParent.GetterAction = () => nested = dictionary[ResourceKey];
        try
        {
            await using var stream = FixtureStream(RetrievedConverterFlag, true, false);
            Load(dictionary, stream, new RecordingFactory());
            await Assert.That(DeferredFixture.GetterParent.GetterCalls).IsEqualTo(0);
            var value = dictionary[ResourceKey];
            await Assert.That(value).IsTypeOf<DeferredFixture.SetterParent>();
            await Assert.That(nested).IsNull();
            await Assert.That(DeferredFixture.GetterParent.Constructions).IsEqualTo(1);
            await Assert.That(DeferredFixture.GetterNode.Constructions).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.GetterParent.Reset();
        }
    }

    /// <summary>Preserves retrieved children when an adjacent legacy-only record forces section fallback.</summary>
    /// <param name="nonsharedFirst">Whether to inflate the nonshared neighbor first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LegacyNeighborPreservesRetrievedObjectsAsync(bool nonsharedFirst)
    {
        const string sharedKey = "shared";
        const string nonsharedKey = "unshared";
        const int rootChildCount = 3;
        const int expectedConstructions = 9;
        DeferredFixture.SetterNode.Constructions = 0;
        DeferredFixture.SetterNode.SetterCalls = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using (var stream = MixedFallbackStream())
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }

        await Assert.That(DeferredFixture.SetterNode.Constructions).IsEqualTo(0);
        var firstKey = nonsharedFirst ? nonsharedKey : sharedKey;
        var secondKey = nonsharedFirst ? sharedKey : nonsharedKey;
        var first = (DeferredFixture.SetterNode)dictionary[firstKey]!;
        await Assert.That(DeferredFixture.SetterNode.Constructions).IsEqualTo(rootChildCount);
        var second = (DeferredFixture.SetterNode)dictionary[secondKey]!;
        var shared = nonsharedFirst ? second : first;
        var nonshared = nonsharedFirst ? first : second;
        await Assert.That(ReferenceEquals(shared, dictionary[sharedKey])).IsTrue();
        var another = (DeferredFixture.SetterNode)dictionary[nonsharedKey]!;
        await Assert.That(ReferenceEquals(nonshared, another)).IsFalse();
        await Assert.That(shared.OriginalChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(shared.OriginalChild.OriginalChild!.Label).IsEqualTo("grandchild");
        await Assert.That(nonshared.OriginalChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(another.OriginalChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(DeferredFixture.SetterNode.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.SetterNode.Constructions).IsEqualTo(expectedConstructions);
    }

    /// <summary>Creates a mixed section by replacing a neighbor debug record with legacy ContentProperty metadata.</summary>
    /// <returns>The explicitly protocol-mutated stream.</returns>
    private static MemoryStream MixedFallbackStream()
    {
        const int firstNestedFlags = 956;
        const int elementFlagsOffset = 3;
        const int linePositionLength = 5;
        const int contentPropertyLength = 3;
        var field = typeof(DeferrableContentBridgeIntegrationNestedTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        Replace(bytes, "NestedNode", "SetterNode");
        bytes[firstNestedFlags] = RetrievedFlag;
        var grandchild = bytes.AsSpan().IndexOf(Convert.FromHexString("030000003622000000"));
        var neighborChild = bytes.AsSpan().IndexOf(Convert.FromHexString("03000000361E000000"));
        var neighborLine = bytes.AsSpan().IndexOf(Convert.FromHexString("3637000000070100"));
        var sectionHeader = bytes.AsSpan().IndexOf(Convert.FromHexString("25EC000000"));
        if (grandchild < 0 || neighborChild < 0 || neighborLine < 0 || sectionHeader < 0)
        {
            throw new InvalidDataException("The authenticated mixed fallback fixture markers changed.");
        }

        bytes[grandchild + elementFlagsOffset] = RetrievedFlag;
        bytes[neighborChild + elementFlagsOffset] = RetrievedFlag;

        // This explicit protocol mutation replaces a neighbor's LinePosition with ContentProperty(Label).
        // ContentProperty is handled by legacy BAML, outside the finite retained-writer cohort.
        var records = new List<byte>(bytes);
        records.RemoveRange(neighborLine, linePositionLength);
        records.InsertRange(neighborLine, Convert.FromHexString("2E0000"));
        var sectionSize = BitConverter.ToInt32(bytes, sectionHeader + 1);
        var adjustedSize = BitConverter.GetBytes(sectionSize - linePositionLength + contentPropertyLength);
        for (var index = 0; index < adjustedSize.Length; index++)
        {
            records[sectionHeader + 1 + index] = adjustedSize[index];
        }

        return new(records.ToArray(), false);
    }

    /// <summary>Mutates authenticated SDK fixture metadata and flags, never claiming SDK provenance for the mutations.</summary>
    /// <param name="flags">The mutated element flags.</param>
    /// <param name="writable">Whether to select the writable mirror.</param>
    /// <param name="nonshared">Whether to mutate the shared-set flag.</param>
    /// <returns>The explicitly mutated fixture stream.</returns>
    private static MemoryStream FixtureStream(int flags, bool writable, bool nonshared)
    {
        var field = typeof(DeferrableContentBridgeIntegrationNestedTests).GetField("MixedFixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        Replace(bytes, "NestedParent", writable ? "SetterParent" : "GetterParent");
        Replace(bytes, "NestedNode", "GetterNode");
        var marker = Convert.FromHexString("030100003620000000240B0100");
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0)
        {
            throw new InvalidDataException("The authenticated nested ElementStart marker changed.");
        }

        bytes[offset + ElementFlagOffset] = checked((byte)flags);
        if (nonshared)
        {
            var keyMarker = Convert.FromHexString("26090000000000000000030000");
            var keyOffset = bytes.AsSpan().IndexOf(keyMarker);
            if (keyOffset < 0)
            {
                throw new InvalidDataException("The authenticated shared key marker changed.");
            }

            bytes[keyOffset + SharedSetOffset] = 1;
        }

        return new(bytes, false);
    }

    /// <summary>Replaces equal-width type names without changing record lengths or the serialized assembly identity.</summary>
    /// <param name="bytes">The mutable fixture bytes.</param>
    /// <param name="original">The original type name.</param>
    /// <param name="replacement">The runtime mirror type name.</param>
    private static void Replace(byte[] bytes, string original, string replacement)
    {
        var source = Encoding.UTF8.GetBytes(original);
        var target = Encoding.UTF8.GetBytes(replacement);
        var offset = bytes.AsSpan().IndexOf(source);
        if (source.Length != target.Length || offset < 0)
        {
            throw new InvalidDataException("The authenticated type metadata changed.");
        }

        target.CopyTo(bytes.AsSpan(offset));
    }

    /// <summary>Uses the same actual supplied-factory boundary as the authenticated nested integration suite.</summary>
    /// <param name="dictionary">The target dictionary.</param>
    /// <param name="stream">The compiled stream.</param>
    /// <param name="factory">The supplied writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Retains observable requests while creating real object writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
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
}
