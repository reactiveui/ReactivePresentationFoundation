// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks a property-assignable collection item after the outer Items sequence is open.</summary>
/// <remarks>The unchanged fixture was compiled by the Microsoft WPF SDK on Fedora; assertions follow pinned WPF source.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationOpenItemsTests
{
    /// <summary>The SDK output with an ordinary child followed by a property-assignable list.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUcAAAAAQURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uT3Blbkl0ZW1zUGFyZW50IAkAAAVsYXRlch8PAAAAAAAIQ2hpbGRyZW4dQQEAAAA7RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25HdWFyZExlYWYfDAEAAQAABUxhYmVsHUcCAAAAQURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uT3Blbkl0ZW1zQnVja2V0HwwCAAIAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADUDAAAAAgAAACVkAAAAJgkAAAAAAAAAAAMAAAA1BAAAAAQAAAALAAA1BgAAAAgAAAADAQAAJAsBAAVmaXJzdJn9NjoAAAAEAwIAADUHAAAACAAAACQMAgAGc2Vjb25kmf02QAAAAAQMBDUJAAAABQAAAAQ1CgAAAAMAAAAC";

    /// <summary>The SHA-256 of the unmodified SDK output.</summary>
    private const string FixtureHash = "7fc79da0d422de2ba8b2c5ad0a2ccd60263785244a72f7062b7c71530a4b87ca";

    /// <summary>The number of ordered children.</summary>
    private const int ItemCount = 2;

    /// <summary>A later property-assignable list is an item once the implicit Items member is open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterPropertyAssignableListIsAddedToOpenItemsAsync()
    {
        DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.GetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.SetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsBucket.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationGuardLeaf.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardLeaf.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsBucket.Constructions).IsEqualTo(0);
        var root = (DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent)dictionary["later"]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.Constructions).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.GetterCalls).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsParent.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardLeaf.Constructions).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsBucket.Constructions).IsEqualTo(1);
        var children = root.Children;
        await Assert.That(children.Count).IsEqualTo(ItemCount);
        await Assert.That(children[0]).IsTypeOf<DeferredFixture.DeferrableContentBridgeIntegrationGuardLeaf>();
        await Assert.That(children[1]).IsTypeOf<DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsBucket>();
        var first = (DeferredFixture.DeferrableContentBridgeIntegrationGuardLeaf)children[0];
        var second = (DeferredFixture.DeferrableContentBridgeIntegrationOpenItemsBucket)children[1];
        await Assert.That(first.Label).IsEqualTo("first");
        await Assert.That(second.Label).IsEqualTo("second");
        await Assert.That(second.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(dictionary["later"], root)).IsTrue();
    }

    /// <summary>Loads the compiled dictionary through the deferred writer boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts deferred writer creation.</summary>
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
