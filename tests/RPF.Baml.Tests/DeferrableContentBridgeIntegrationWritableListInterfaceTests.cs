// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks SDK PropertyComplexStart/End implicit list records in deferred resources.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationWritableListInterfaceTests
{
    // Microsoft WPF SDK net10.0-windows compiled on Fedora from Interface.xaml:
    // ResourceDictionary with shared/nonshared WritableInterfaceParent resources, each containing
    // Children with WritableListNode Label="first", followed by Label=AfterLabel.
    // AssemblyName=Fixture, namespace DeferredFixture; writable IList<WritableListNode>.
    /// <summary>The fixture SharedKey value.</summary>
    private const string SharedKey = "shared";

    /// <summary>The fixture AfterLabel value.</summary>
    private const string AfterLabel = "after";

    /// <summary>The fixture ReaderTypeName value.</summary>
    private const string ReaderTypeName = "RPF.Baml.BamlDocumentReader";

    /// <summary>The fixture PopulateMethod value.</summary>
    private const string PopulateMethod = "Populate";

    /// <summary>The native element closing record.</summary>
    private const byte ElementEndRecord = 4;

    /// <summary>The number of resource lookups.</summary>
    private const int LookupCount = 2;

    /// <summary>The native element opening record.</summary>
    private const byte ElementStartRecord = 3;

    /// <summary>The native complex property opening record.</summary>
    private const byte ComplexStartRecord = 7;

    /// <summary>The native complex property closing record.</summary>
    private const byte ComplexEndRecord = 8;

    /// <summary>The SDK scalar property identifier.</summary>
    private const byte LabelMemberId = 2;

    /// <summary>The unmodified SDK compiled dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HS0AAAAAJ0RlZmVycmVkRml4dHVyZS5Xcml0YWJsZUludGVyZmFjZVBhcmVudCAKAAAGc2hhcmVkHw8AAAAAAAhDaGlsZHJlbh0mAQAAACBEZWZlcnJlZEZpeHR1cmUuV3JpdGFibGVMaXN0Tm9kZR8MAQABAAAFTGFiZWwfDAIAAAAABUxhYmVsIAwBAAh1bnNoYXJlZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACWaAAAAJgkAAAAAAAAAACYJAQBDAAAAAAEDAAAANQIAAAACAAAABwAANjAAAAADAQAANlgAAAAkCwEABWZpcnN0mf02bwAAAAQIJAsCAAVhZnRlcpn9NvkAAAAEAwAAADUDAAAAAgAAAAcAADZDAAAAAwEAADZrAAAAJAsBAAVmaXJzdJn9NoIAAAAECCQLAgAFYWZ0ZXKZ/TYMAQAABAQ1BAAAAAMAAAAC";

    /// <summary>The SHA-256 of the unmodified compiler output.</summary>
    private const string FixtureHash = "03571d1a949b0ac7ebd5fa5210c62a35cdce7de796f8985682a911d168faf9b4";

    /// <summary>The number of children in each resource.</summary>
    private const int ChildCount = 1;

    // Framing expectations derive from native Baml2006Reader and CollectionReflector source; no native runtime execution.
    /// <summary>Retains existing list identity, ordered children and deferred factory timing.</summary>
    /// <param name="nonshared">Whether to exercise the SDK nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WritableListIsPopulatedLazilyAsync(bool nonshared)
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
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
        var resourceName = nonshared ? "unshared" : SharedKey;
        var first = (DeferredFixture.WritableInterfaceParent)dictionary[resourceName]!;
        var second = (DeferredFixture.WritableInterfaceParent)dictionary[resourceName]!;
        var expectedParents = nonshared ? LookupCount : 1;
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(expectedParents);
        await Assert.That(ReferenceEquals(first.OriginalChildren, first.Children)).IsTrue();
        await Assert.That(first.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(first.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(first.Label).IsEqualTo(AfterLabel);
        await Assert.That(second.Label).IsEqualTo(AfterLabel);
        await Assert.That(second.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
        await Assert.That(factory.Writers).IsEqualTo(expectedParents);
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(expectedParents);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(expectedParents * ChildCount);
    }

    /// <summary>Defers null and failing collection getters until resource lookup.</summary>
    /// <param name="throwGetter">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidCollectionGetterFailsOnlyAtInflationAsync(bool throwGetter)
    {
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.ReturnNull = !throwGetter;
        DeferredFixture.WritableInterfaceParent.ThrowGetter = throwGetter;
        try
        {
            var dictionary = new DeferredFixture.DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(Convert.FromBase64String(Fixture), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(() => _ = dictionary[SharedKey]).Throws<Exception>();
            await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.WritableInterfaceParent.ReturnNull = false;
            DeferredFixture.WritableInterfaceParent.ThrowGetter = false;
        }
    }

    /// <summary>Rejects an element end while the native list property is still open before user code executes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnclosedListPropertyIsRejectedDuringPreflightAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        var bytes = Convert.FromBase64String(Fixture);
        const int listEndOffset = 1028;
        await Assert.That(bytes[listEndOffset]).IsEqualTo(ComplexEndRecord);
        bytes[listEndOffset] = ElementEndRecord;
        await using var stream = new MemoryStream(bytes, false);
        var factory = new RecordingFactory();
        await Assert.That(() => Load(new DeferredFixture.DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
        await Assert.That(factory.Writers).IsEqualTo(0);
    }

    /// <summary>Accepts all native property end record variants through the shared closing path.</summary>
    /// <param name="endRecord">The native complex, array or list property end record.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((byte)8)]
    [Arguments((byte)10)]
    [Arguments((byte)12)]
    public async Task PropertyEndVariantsCloseListAsync(byte endRecord)
    {
        var bytes = Convert.FromBase64String(Fixture);
        bytes[1028] = endRecord;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        var resource = (DeferredFixture.WritableInterfaceParent)dictionary[SharedKey]!;
        await Assert.That(resource.OriginalChildren.Count).IsEqualTo(1);
        await Assert.That(resource.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(resource.Label).IsEqualTo(AfterLabel);
        await Assert.That(factory.Writers).IsEqualTo(1);
    }

    /// <summary>Closes an empty complex list member without retrieving or assigning its value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyComplexListMemberPreservesConstructorCollectionAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        await using var documentStream = new MemoryStream(Convert.FromBase64String(Fixture), false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DeferredFixture.DictionaryRoot(), binary], null)!;
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);

        // Synthetic bounded protocol fragment reuses the actual SDK owner's type/member tables.
        // Empty property syntax is rejected by the SDK, so this is explicitly a protocol case.
        await using var fragment = new MemoryStream([ElementStartRecord, 0, 0, 0, ComplexStartRecord, 0, 0, ComplexEndRecord, ElementEndRecord], false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var schema = System.Windows.Markup.XamlReader.GetWpfSchemaContext();
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(parser, [schema])!;
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        using var writer = new XamlObjectWriter(schema);
        using var reader = nodes.GetReader();
        while (reader.Read())
        {
            writer.WriteNode(reader);
        }

        var resource = (DeferredFixture.WritableInterfaceParent)writer.Result!;
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(1);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        await Assert.That(resource.OriginalChildren.Count).IsEqualTo(0);
    }

    /// <summary>Replays an empty string reference property as the native StartMember/EndMember sequence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyReferenceMemberRetainsDefaultValueAsync()
    {
        DeferredFixture.WritableInterfaceParent.Constructions = 0;
        DeferredFixture.WritableInterfaceParent.LabelSetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.GetterCalls = 0;
        DeferredFixture.WritableInterfaceParent.SetterCalls = 0;
        DeferredFixture.WritableListNode.Constructions = 0;
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        await using var documentStream = new MemoryStream(Convert.FromBase64String(Fixture), false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DeferredFixture.DictionaryRoot(), binary], null)!;
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);

        // Synthetic bounded protocol fragment reuses the actual SDK owner's type/member tables.
        // Attribute 2 is the SDK owner-qualified string Label property. Expected behavior is
        // inferred from native StartMember/EndMember source; native runtime was not executed.
        await using var fragment = new MemoryStream([ElementStartRecord, 0, 0, 0, ComplexStartRecord, LabelMemberId, 0, ComplexEndRecord, ElementEndRecord], false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var schema = System.Windows.Markup.XamlReader.GetWpfSchemaContext();
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(parser, [schema])!;
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        using var writer = new XamlObjectWriter(schema);
        using var reader = nodes.GetReader();
        while (reader.Read())
        {
            writer.WriteNode(reader);
        }

        var resource = (DeferredFixture.WritableInterfaceParent)writer.Result!;
        await Assert.That(DeferredFixture.WritableInterfaceParent.Constructions).IsEqualTo(1);
        await Assert.That(DeferredFixture.WritableInterfaceParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableInterfaceParent.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        await Assert.That(resource.OriginalChildren.Count).IsEqualTo(0);
        await Assert.That(resource.Label).IsNull();
        await Assert.That(DeferredFixture.WritableInterfaceParent.LabelSetterCalls).IsEqualTo(0);
    }

    /// <summary>Supplies a real writer factory at the compiled document boundary.</summary>
    /// <param name="dictionary">The component resource dictionary.</param>
    /// <param name="stream">The compiled SDK document.</param>
    /// <param name="factory">The supplied deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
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
