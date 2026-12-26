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

/// <summary>Checks compiled deferred properties declared as ICollection of node.</summary>
/// <remarks>
/// The unchanged one-child dictionary was compiled by the WPF SDK on Fedora. The compiler
/// rejected the attempted getter-only and two-child ICollection&lt;T&gt; fixture shapes;
/// the two-child case below is a labeled protocol mutation, not compiler output or a native receipt.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationGenericCollectionTests
{
    /// <summary>The original SDK dictionary with shared and nonshared resources.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HU8AAAAASURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uR2VuZXJpY0NvbGxlY3Rpb25QYXJlbnQgCgAABnNoYXJlZB8PAAAAAAAIQ2hpbGRyZW4dJQEAAAAfRGVmZXJyZWRGaXh0dXJlLkdlbmVyaWNPbmx5Tm9kZR8MAQABAAAFTGFiZWwgDAEACHVuc2hhcmVkA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANQMAAAACAAAAJZoAAAAmCQAAAAAAAAAAJgkBAEMAAAAAAQMAAAA1BAAAAAQAAAAHAAA1BQAAAAYAAAADAQAANQYAAAAIAAAAJAsBAAVmaXJzdJn9Nh4AAAAECAQ1CAAAAAUAAAADAAAANQkAAAAEAAAABwAANQoAAAAGAAAAAwEAADULAAAACAAAACQLAQAFZmlyc3SZ/TYeAAAABAgENQ0AAAAFAAAABDUOAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the unmodified SDK output.</summary>
    private const string FixtureHash = "615cbb62c707f7155f83c372b7d261f1c2856e5d10c24c2040b9ca586c95a86d";

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The first SDK child label.</summary>
    private const string FirstLabel = "first";

    /// <summary>The number of lookups in the sharing test.</summary>
    private const int LookupCount = 2;

    /// <summary>The number of synthetic child items.</summary>
    private const int SyntheticItemCount = 2;

    /// <summary>Inflates the unchanged SDK resource lazily through an explicit generic Add.</summary>
    /// <param name="nonshared">Whether to use the nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SdkCollectionPropertyRetainsConstructorOwnedCollectionAsync(bool nonshared)
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        await Assert.That(typeof(System.Collections.IList).IsAssignableFrom(typeof(GenericOnlyList))).IsFalse();
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : SharedKey;
        var first = (DeferrableContentBridgeIntegrationGenericCollectionParent)dictionary[resourceName]!;
        var second = (DeferrableContentBridgeIntegrationGenericCollectionParent)dictionary[resourceName]!;
        var expected = nonshared ? LookupCount : 1;
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.SetterCalls).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await CheckSingleResource(first);
        await CheckSingleResource(second);
    }

    /// <summary>Replays two ordered children in a synthetic mutation of the SDK resource section.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyntheticTwoChildSectionUsesExplicitGenericAddInOrderAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(AddSyntheticSecondChild(bytes), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationGenericCollectionParent)dictionary[SharedKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.SetterCalls).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(SyntheticItemCount);
        await Assert.That(ReferenceEquals(root.Children, root.OriginalChildren)).IsTrue();
        await Assert.That(root.OriginalChildren.AddCalls).IsEqualTo(SyntheticItemCount);
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(SyntheticItemCount);
        await Assert.That(root.OriginalChildren[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(root.OriginalChildren[1].Label).IsEqualTo("other");
    }

    /// <summary>Defers null and throwing collection getters until resource inflation.</summary>
    /// <param name="throwGetter">Whether the getter throws rather than returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidGenericCollectionGetterFailsOnlyDuringInflationAsync(bool throwGetter)
    {
        ResetCounts();
        DeferrableContentBridgeIntegrationGenericCollectionParent.ReturnNull = !throwGetter;
        DeferrableContentBridgeIntegrationGenericCollectionParent.ThrowGetter = throwGetter;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(Convert.FromBase64String(Fixture), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(0);
            await Assert.That(() => _ = dictionary[SharedKey]).Throws<Exception>();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(factory.Roots.Count).IsEqualTo(1);
            await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(1);
            await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.SetterCalls).IsEqualTo(0);
            await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(0);
            await Assert.That(factory.Roots[0].LastReturned).IsNull();
            await Assert.That(factory.Roots[0].OriginalChildren.AddCalls).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationGenericCollectionParent.ReturnNull = false;
            DeferrableContentBridgeIntegrationGenericCollectionParent.ThrowGetter = false;
        }
    }

    /// <summary>Preserves the returned collection and its item when explicit generic Add fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitGenericAddFailureOccursOnlyDuringInflationAsync()
    {
        ResetCounts();
        DeferrableContentBridgeIntegrationGenericCollectionParent.UseFailingCollection = true;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(Convert.FromBase64String(Fixture), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(0);
            await Assert.That(() => _ = dictionary[SharedKey]).Throws<Exception>();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(factory.Roots.Count).IsEqualTo(1);
            var root = factory.Roots[0];
            await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls).IsEqualTo(1);
            await Assert.That(DeferrableContentBridgeIntegrationGenericCollectionParent.SetterCalls).IsEqualTo(0);
            await Assert.That(ReferenceEquals(root.LastReturned, root.FailingChildren)).IsTrue();
            await Assert.That(root.FailingChildren.AddCalls).IsEqualTo(1);
            await Assert.That(root.FailingChildren.LastItem).IsNotNull();
            await Assert.That(root.FailingChildren.LastItem!.Label).IsEqualTo(FirstLabel);
            await Assert.That(root.FailingChildren.Count).IsEqualTo(0);
            await Assert.That(root.OriginalChildren.AddCalls).IsEqualTo(0);
            await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationGenericCollectionParent.UseFailingCollection = false;
        }
    }

    /// <summary>Resets fixture observations for one independent test.</summary>
    private static void ResetCounts()
    {
        DeferrableContentBridgeIntegrationGenericCollectionParent.Constructions = 0;
        DeferrableContentBridgeIntegrationGenericCollectionParent.GetterCalls = 0;
        DeferrableContentBridgeIntegrationGenericCollectionParent.SetterCalls = 0;
        GenericOnlyNode.Constructions = 0;
    }

    /// <summary>Checks one unchanged SDK resource and its constructor-owned collection.</summary>
    /// <param name="root">The inflated resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckSingleResource(DeferrableContentBridgeIntegrationGenericCollectionParent root)
    {
        await Assert.That(ReferenceEquals(root.Children, root.OriginalChildren)).IsTrue();
        await Assert.That(root.OriginalChildren.AddCalls).IsEqualTo(1);
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        await Assert.That(root.OriginalChildren[0].Label).IsEqualTo(FirstLabel);
    }

    /// <summary>Inserts a second child record into the first bounded SDK resource.</summary>
    /// <param name="bytes">The authenticated original SDK output.</param>
    /// <returns>The synthetic two-child compiled document.</returns>
    private static byte[] AddSyntheticSecondChild(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("259A0000002609000000000000000026090100430000000001");
        var childMarker = Convert.FromHexString("03010000350600000008000000240B010005666972737499FD361E00000004");
        var section = UniqueOffset(bytes, sectionMarker);
        var child = UniqueOffset(bytes, childMarker);
        var copy = childMarker.AsSpan().ToArray();
        var textOffset = copy.AsSpan().IndexOf("first"u8);
        if (textOffset < 0)
        {
            throw new InvalidDataException("The authenticated SDK child text changed.");
        }

        "other"u8.CopyTo(copy.AsSpan(textOffset));
        const int lengthOffset = 1;
        const int secondKeyOffset = 19;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + lengthOffset));
        var key = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + lengthOffset), length + copy.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset), key + copy.Length);
        var insertion = child + childMarker.Length;
        var result = new byte[bytes.Length + copy.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        copy.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + copy.Length));
        return result;
    }

    /// <summary>Finds exactly one SDK marker before mutation.</summary>
    /// <param name="bytes">The original compiler output.</param>
    /// <param name="marker">The record marker.</param>
    /// <returns>The unique offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK record marker changed.");
        }

        return offset;
    }

    /// <summary>Loads the compiled dictionary through the deferred writer boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled BAML document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts deferred writer requests.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets the resource roots observed during writer initialization.</summary>
        internal List<DeferrableContentBridgeIntegrationGenericCollectionParent> Roots { get; } = [];

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferrableContentBridgeIntegrationGenericCollectionParent root)
                {
                    Roots.Add(root);
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
