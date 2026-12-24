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
public sealed class DeferrableContentBridgeIntegrationWritableListTests
{
    // Microsoft WPF SDK net10.0-windows compiled on Fedora from Collection.xaml:
    // ResourceDictionary with shared/nonshared WritableListParent resources, each containing
    // Children with WritableListNode Label="first", then "second", followed by Label=AfterLabel.
    // AssemblyName=Fixture, namespace DeferredFixture; writable List<WritableListNode>.
    /// <summary>The fixture SharedKey value.</summary>
    private const string SharedKey = "shared";

    /// <summary>The fixture AfterLabel value.</summary>
    private const string AfterLabel = "after";

    /// <summary>The native element closing record.</summary>
    private const byte ElementEndRecord = 4;

    /// <summary>The native list property closing record.</summary>
    private const byte ListEndRecord = 12;

    /// <summary>The unmodified SDK compiled dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HSgAAAAAIkRlZmVycmVkRml4dHVyZS5Xcml0YWJsZUxpc3RQYXJlbnQgCgAABnNoYXJlZB8PAAAAAAAIQ2hpbGRyZW4dJgEAAAAgRGVmZXJyZWRGaXh0dXJlLldyaXRhYmxlTGlzdE5vZGUfDAEAAQAABUxhYmVsHwwCAAAAAAVMYWJlbCAMAQAIdW5zaGFyZWQD9P0ANhUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANlcAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANo4AAAAlyAAAACYJAAAAAAAAAAAmCQEAWgAAAAABAwAAADUCAAAAAgAAAAsAADZOAAAAAwEAACQLAQAFZmlyc3SZ/TZlAAAABAMBAAA2dQAAACQMAQAGc2Vjb25kmf02jAAAAAQMJAsCAAVhZnRlcpn9NggBAAAEAwAAADUDAAAAAgAAAAsAADZhAAAAAwEAACQLAQAFZmlyc3SZ/TZ4AAAABAMBAAA2iAAAACQMAQAGc2Vjb25kmf02nwAAAAQMJAsCAAVhZnRlcpn9NhsBAAAEBDUEAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the unmodified compiler output.</summary>
    private const string FixtureHash = "1e39242121f4f021e55f544450d5c3977dcab55f73417120b159cb8013f69261";

    /// <summary>The number of children in each resource.</summary>
    private const int ChildCount = 2;

/// <summary>Retains existing list identity, ordered children and deferred factory timing.</summary>
    /// <param name="nonshared">Whether to exercise the SDK nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WritableListIsPopulatedLazilyAsync(bool nonshared)
    {
        DeferredFixture.WritableListParent.Constructions = 0;
        DeferredFixture.WritableListParent.GetterCalls = 0;
        DeferredFixture.WritableListParent.SetterCalls = 0;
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
        await Assert.That(DeferredFixture.WritableListParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListNode.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : SharedKey;
        var first = (DeferredFixture.WritableListParent)dictionary[resourceName]!;
        var second = (DeferredFixture.WritableListParent)dictionary[resourceName]!;
        var expectedParents = nonshared ? ChildCount : 1;
        await Assert.That(DeferredFixture.WritableListParent.GetterCalls).IsEqualTo(expectedParents);
        await Assert.That(ReferenceEquals(first.OriginalChildren, first.Children)).IsTrue();
        await Assert.That(first.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(first.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(first.OriginalChildren[1].Label).IsEqualTo("second");
        await Assert.That(first.Label).IsEqualTo(AfterLabel);
        await Assert.That(second.Label).IsEqualTo(AfterLabel);
        await Assert.That(second.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await Assert.That(DeferredFixture.WritableListParent.SetterCalls).IsEqualTo(0);
        await Assert.That(factory.Writers).IsEqualTo(expectedParents);
        await Assert.That(DeferredFixture.WritableListParent.Constructions).IsEqualTo(expectedParents);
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
        DeferredFixture.WritableListParent.GetterCalls = 0;
        DeferredFixture.WritableListParent.SetterCalls = 0;
        DeferredFixture.WritableListParent.ReturnNull = !throwGetter;
        DeferredFixture.WritableListParent.ThrowGetter = throwGetter;
        try
        {
            var dictionary = new DeferredFixture.DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(Convert.FromBase64String(Fixture), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(DeferredFixture.WritableListParent.GetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(() => _ = dictionary[SharedKey]).Throws<Exception>();
            await Assert.That(DeferredFixture.WritableListParent.GetterCalls).IsEqualTo(1);
            await Assert.That(DeferredFixture.WritableListParent.SetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.WritableListParent.ReturnNull = false;
            DeferredFixture.WritableListParent.ThrowGetter = false;
        }
    }

    /// <summary>Rejects an element end while the native list property is still open before user code executes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnclosedListPropertyIsRejectedDuringPreflightAsync()
    {
        DeferredFixture.WritableListParent.Constructions = 0;
        DeferredFixture.WritableListParent.GetterCalls = 0;
        DeferredFixture.WritableListParent.SetterCalls = 0;
        var bytes = Convert.FromBase64String(Fixture);
        const int listEndOffset = 1046;
        await Assert.That(bytes[listEndOffset]).IsEqualTo(ListEndRecord);
        bytes[listEndOffset] = ElementEndRecord;
        await using var stream = new MemoryStream(bytes, false);
        var factory = new RecordingFactory();
        await Assert.That(() => Load(new DeferredFixture.DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(DeferredFixture.WritableListParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.WritableListParent.SetterCalls).IsEqualTo(0);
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
        bytes[1046] = endRecord;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        var resource = (DeferredFixture.WritableListParent)dictionary[SharedKey]!;
        await Assert.That(resource.OriginalChildren.Count).IsEqualTo(ChildCount);
        await Assert.That(resource.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(resource.Label).IsEqualTo(AfterLabel);
        await Assert.That(factory.Writers).IsEqualTo(1);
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
