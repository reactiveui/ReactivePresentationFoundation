// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks nonmonotonic and overlapping deferred value positions.</summary>
/// <remarks>
/// The original dictionaries are authenticated WPF SDK outputs; changed key offsets are
/// synthetic protocol controls. Expected reading behavior follows pinned WPF source.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationNonmonotonicOffsetsTests
{
    /// <summary>The three-key SDK fixture hash.</summary>
    private const string ThreeKeyHash = "8fba931064d2fd7ec660f65365cf9aed34b74f127c76a9bea9a9567ec11c236d";

    /// <summary>The nested-object SDK fixture hash.</summary>
    private const string NestedHash = "97129499c4c8f2e708acdaa77c2b52845c3b9e9a99b3215eb121ed2a5a43642d";

    /// <summary>The first key in the three-key fixture.</summary>
    private const string RealKey = "real";

    /// <summary>The second key in the three-key fixture.</summary>
    private const string AliasKey = "empty-shared";

    /// <summary>The third key in the three-key fixture.</summary>
    private const string LaterKey = "empty-unshared";

    /// <summary>The shared key in the nested-object fixture.</summary>
    private const string SharedKey = "shared";

    /// <summary>The nonshared key in the nested-object fixture.</summary>
    private const string UnsharedKey = "unshared";

    /// <summary>The label in the second serialized value.</summary>
    private const string MiddleLabel = "unused1";

    /// <summary>The label in the third serialized value.</summary>
    private const string LastLabel = "unused2";

    /// <summary>The nested node label.</summary>
    private const string ImplicitLabel = "implicit";

    /// <summary>The SDK key offset field relative to the deferred section marker.</summary>
    private const int FirstKeyOffset = 9;

    /// <summary>The second key offset field relative to the deferred section marker.</summary>
    private const int SecondKeyOffset = 19;

    /// <summary>The third key offset field relative to the deferred section marker.</summary>
    private const int ThirdKeyOffset = 29;

    /// <summary>The first value position relative to the two-key section marker.</summary>
    private const int NestedValueStart = 25;

    /// <summary>The number of keys in the three-key fixture.</summary>
    private const int KeyCount = 3;

    /// <summary>The total number of real writers in the nonshared lookup test.</summary>
    private const int ExpectedWriters = 4;

    /// <summary>The total node count after a complete parent and two nested-root lookups.</summary>
    private const int ExpectedNestedNodes = 5;

    /// <summary>Seeks each key independently even when positions decrease and the first is nonzero.</summary>
    /// <param name="reverse">Whether to request keys in reverse serialized order.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonmonotonicOffsetsAreIndependentAndLazyAsync(bool reverse)
    {
        WritableInterfaceParent.Constructions = 0;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeNonmonotonic(GetThreeKeyFixture()), false))
        {
            Load(dictionary, stream, factory);
        }

        var lease = GetReaderLease(dictionary);
        await Assert.That(lease).IsNotNull();
        await Assert.That(dictionary.Count).IsEqualTo(KeyCount);
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(0);
        var firstKey = reverse ? AliasKey : RealKey;
        var secondKey = reverse ? RealKey : AliasKey;
        var first = (WritableInterfaceParent)dictionary[firstKey]!;
        var second = (WritableInterfaceParent)dictionary[secondKey]!;
        var real = reverse ? second : first;
        var alias = reverse ? first : second;
        await Assert.That(real.Label).IsEqualTo(LastLabel);
        await Assert.That(alias.Label).IsEqualTo(RealKey);
        await Assert.That(ReferenceEquals(real, alias)).IsFalse();
        await Assert.That(ReferenceEquals(dictionary[RealKey], real)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[AliasKey], alias)).IsTrue();
        var later = (WritableInterfaceParent)dictionary[LaterKey]!;
        var laterAgain = (WritableInterfaceParent)dictionary[LaterKey]!;
        await Assert.That(later.Label).IsEqualTo(MiddleLabel);
        await Assert.That(laterAgain.Label).IsEqualTo(MiddleLabel);
        await Assert.That(ReferenceEquals(later, laterAgain)).IsFalse();
        await Assert.That(factory.Writers).IsEqualTo(ExpectedWriters);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(ExpectedWriters);
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), lease)).IsTrue();
    }

    /// <summary>Distinct shared keys can alias a later value before a following key seeks backward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonmonotonicAliasedKeysCacheSeparatelyAsync()
    {
        WritableInterfaceParent.Constructions = 0;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeNonmonotonicAlias(GetThreeKeyFixture()), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        var real = (WritableInterfaceParent)dictionary[RealKey]!;
        var alias = (WritableInterfaceParent)dictionary[AliasKey]!;
        await Assert.That(real.Label).IsEqualTo(MiddleLabel);
        await Assert.That(alias.Label).IsEqualTo(MiddleLabel);
        await Assert.That(ReferenceEquals(real, alias)).IsFalse();
        await Assert.That(ReferenceEquals(dictionary[RealKey], real)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[AliasKey], alias)).IsTrue();
        var later = (WritableInterfaceParent)dictionary[LaterKey]!;
        await Assert.That(later.Label).IsEqualTo(RealKey);
        await Assert.That(factory.Writers).IsEqualTo(KeyCount);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(KeyCount);
        await Assert.That(GetReaderLease(dictionary)).IsNotNull();
    }

    /// <summary>An offset inside a previous root can independently start at a nested object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingRootsStopAtTheirOwnEndObjectAsync()
    {
        DeferrableContentBridgeIntegrationComplexAfterParent.Constructions = 0;
        DeferrableContentBridgeIntegrationComplexAfterItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeOverlappingRoots(GetNestedFixture()), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationComplexAfterParent)dictionary[SharedKey]!;
        var nested = (DeferrableContentBridgeIntegrationPopulatedNode)dictionary[UnsharedKey]!;
        var nestedAgain = (DeferrableContentBridgeIntegrationPopulatedNode)dictionary[UnsharedKey]!;
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        var original = root.OriginalChildren[0][0];
        await Assert.That(original.Label).IsEqualTo(ImplicitLabel);
        await Assert.That(nested.Label).IsEqualTo(ImplicitLabel);
        await Assert.That(nestedAgain.Label).IsEqualTo(ImplicitLabel);
        await Assert.That(ReferenceEquals(original, nested)).IsFalse();
        await Assert.That(ReferenceEquals(nested, nestedAgain)).IsFalse();
        await Assert.That(ReferenceEquals(dictionary[SharedKey], root)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(KeyCount);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(ExpectedNestedNodes);
        await Assert.That(GetReaderLease(dictionary)).IsNotNull();
    }

    /// <summary>Reads and verifies the original three-key SDK output.</summary>
    /// <returns>The compiled dictionary bytes.</returns>
    private static byte[] GetThreeKeyFixture() =>
        GetFixture(typeof(DeferrableContentBridgeIntegrationEmptyValuesTests), ThreeKeyHash);

    /// <summary>Reads and verifies the original nested-object SDK output.</summary>
    /// <returns>The compiled dictionary bytes.</returns>
    private static byte[] GetNestedFixture() =>
        GetFixture(typeof(DeferrableContentBridgeIntegrationComplexAfterItemsTests), NestedHash);

    /// <summary>Obtains an authenticated fixture constant from its related tests.</summary>
    /// <param name="type">The fixture-owning test type.</param>
    /// <param name="hash">The expected SHA-256.</param>
    /// <returns>The compiled document.</returns>
    private static byte[] GetFixture(Type type, string hash)
    {
        var field = type.GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(hash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Changes key positions from serialized order to last, first, middle.</summary>
    /// <param name="bytes">The original three-key SDK output.</param>
    /// <returns>The synthetic nonmonotonic document.</returns>
    private static byte[] MakeNonmonotonic(byte[] bytes)
    {
        var section = FindThreeKeySection(bytes);
        var middle = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset));
        var last = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + FirstKeyOffset), last);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), 0);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), middle);
        return bytes;
    }

    /// <summary>Points two keys at the middle value and then seeks back to the first.</summary>
    /// <param name="bytes">The original three-key SDK output.</param>
    /// <returns>The synthetic aliased nonmonotonic document.</returns>
    private static byte[] MakeNonmonotonicAlias(byte[] bytes)
    {
        var section = FindThreeKeySection(bytes);
        var middle = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + FirstKeyOffset), middle);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), middle);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), 0);
        return bytes;
    }

    /// <summary>Points the second key at the first resource's nested node header.</summary>
    /// <param name="bytes">The original nested-object SDK output.</param>
    /// <returns>The synthetic overlapping document.</returns>
    private static byte[] MakeOverlappingRoots(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("25800100002609000000000000000026090100B60000000001");
        var nestedMarker = Convert.FromHexString("03020000350600000006000000240E010008696D706C6963697499FD363C00000004");
        var section = UniqueOffset(bytes, sectionMarker);
        var nested = UniqueOffset(bytes, nestedMarker);
        var relative = nested - (section + NestedValueStart);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), relative);
        return bytes;
    }

    /// <summary>Finds the authenticated three-key section.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The section offset.</returns>
    private static int FindThreeKeySection(byte[] bytes)
    {
        var marker = Convert.FromHexString("257E00000026090000000000000000260901001E0000000000260902003F0000000001");
        return UniqueOffset(bytes, marker);
    }

    /// <summary>Finds one unique SDK record marker.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <param name="marker">The record marker.</param>
    /// <returns>The unique offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK marker changed.");
        }

        return offset;
    }

    /// <summary>Reads the retained compiled-content lease without materializing a value.</summary>
    /// <param name="dictionary">The resource dictionary.</param>
    /// <returns>The retained lease.</returns>
    private static object? GetReaderLease(ResourceDictionary dictionary) =>
        typeof(ResourceDictionary).GetField("_compiledContentLease", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dictionary);

    /// <summary>Loads compiled BAML using the supplied deferred writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts deferred writer requests.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the deferred writer count.</summary>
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
