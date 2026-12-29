// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks canonical SDK PropertyIListStart/End records in deferred resources.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationCollectionTests
{
    // Microsoft WPF SDK net10.0-windows compiled on Fedora from Collection.xaml:
    // ResourceDictionary with shared/nonshared CollectionParent resources, each containing
    // Children with CollectionNode Label="first", then "second", followed by Label="after".
    // AssemblyName=Fixture, namespace DeferredFixture; getter-only List<CollectionNode>.
    /// <summary>The unmodified SDK compiled dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HSYAAAAAIERlZmVycmVkRml4dHVyZS5Db2xsZWN0aW9uUGFyZW50IAoAAAZzaGFyZWQfDwAAAAAACENoaWxkcmVuHSQBAAAAHkRlZmVycmVkRml4dHVyZS5Db2xsZWN0aW9uTm9kZR8MAQABAAAFTGFiZWwfDAIAAAAABUxhYmVsIAwBAAh1bnNoYXJlZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACXSAAAAJgkAAAAAAAAAACYJAQBfAAAAAAEDAAAANQIAAAACAAAACwAANikAAAADAQAANkoAAAAkCwEABWZpcnN0mf02XwAAAAQDAQAANm8AAAAkDAEABnNlY29uZJn9NoQAAAAEDCQLAgAFYWZ0ZXKZ/Tb6AAAABAMAAAA1AwAAAAIAAAALAAA2PAAAAAMBAAA2XQAAACQLAQAFZmlyc3SZ/TZyAAAABAMBAAA2ggAAACQMAQAGc2Vjb25kmf02lwAAAAQMJAsCAAVhZnRlcpn9Ng0BAAAEBDUEAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the unmodified compiler output.</summary>
    private const string FixtureHash = "f8f7a7b8e0ee32fff66a65116a7b609867ecc5e943bff97658a2e0f414127f7f";

    /// <summary>The first canonical PropertyIListEnd record location.</summary>
    private const int CollectionEndOffset = 1047;

    /// <summary>The number of children in each resource.</summary>
    private const int ChildCount = 2;

    /// <summary>The canonical collection closing record.</summary>
    private const byte CollectionEndRecord = 12;

    /// <summary>The element end before the list property closes.</summary>
    private const byte ComplexEndRecord = 4;

    /// <summary>Retains existing list identity, ordered children and deferred factory timing.</summary>
    /// <param name="nonshared">Whether to exercise the SDK nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetterOnlyListIsPopulatedLazilyAsync(bool nonshared)
    {
        DeferredFixture.CollectionParent.Constructions = 0;
        DeferredFixture.CollectionParent.GetterCalls = 0;
        DeferredFixture.CollectionNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionNode.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : "shared";
        var first = (DeferredFixture.CollectionParent)dictionary[resourceName]!;
        var second = (DeferredFixture.CollectionParent)dictionary[resourceName]!;
        var expectedParents = nonshared ? ChildCount : 1;
        await Assert.That(DeferredFixture.CollectionParent.GetterCalls).IsEqualTo(expectedParents);
        await Assert.That(ReferenceEquals(first.OriginalChildren, first.Children)).IsTrue();
        await Assert.That(first.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(first.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(first.OriginalChildren[1].Label).IsEqualTo("second");
        await Assert.That(first.Label).IsEqualTo("after");
        await Assert.That(second.Label).IsEqualTo("after");
        await Assert.That(second.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await Assert.That(factory.Writers).IsEqualTo(expectedParents);
        await Assert.That(DeferredFixture.CollectionParent.Constructions).IsEqualTo(expectedParents);
        await Assert.That(DeferredFixture.CollectionNode.Constructions).IsEqualTo(expectedParents * ChildCount);
    }

    /// <summary>Rejects an element end while the collection property remains open before constructing resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnclosedCollectionPropertyIsRejectedBeforeReplayAsync()
    {
        DeferredFixture.CollectionParent.Constructions = 0;
        DeferredFixture.CollectionParent.GetterCalls = 0;
        DeferredFixture.CollectionNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(bytes[CollectionEndOffset]).IsEqualTo(CollectionEndRecord);

        // Protocol-negative mutation only: replace PropertyIListEnd with ElementEnd.
        bytes[CollectionEndOffset] = ComplexEndRecord;
        await using var stream = new MemoryStream(bytes, false);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.CollectionNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Supplies a real writer factory at the compiled document boundary.</summary>
    /// <param name="dictionary">The component resource dictionary.</param>
    /// <param name="stream">The compiled SDK document.</param>
    /// <param name="factory">The supplied deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts writer creation without substituting object construction.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the deferred writer request count.</summary>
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
