// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks SDK-compiled deferred collection-valued list items.</summary>
/// <remarks>
/// Microsoft WPF SDK net10.0-windows generated these unchanged BAML files on Fedora.
/// Each outer getter-only List&lt;NestedItem&gt; contains concrete ICollection&lt;NestedNode&gt; items;
/// the nonempty fixture gives one such item implicit nested content. The expected framing
/// follows pinned WPF source; it is not a native runtime receipt.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationNestedCollectionItemTests
{
    /// <summary>The SDK output for shared and nonshared resources with two empty collection-valued items.</summary>
    private const string EmptyFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUQAAAAAPkRlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uTmVzdGVkUGFyZW50IAoAAAZzaGFyZWQfDwAAAAAACENoaWxkcmVuHUIBAAAAPERlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uTmVzdGVkSXRlbR8MAQABAAAFTGFiZWwgDAEACHVuc2hhcmVkA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANQMAAAACAAAAJdoAAAAmCQAAAAAAAAAAJgkBAGMAAAAAAQMAAAA1BAAAAAQAAAALAAA1BQAAAAYAAAADAQAANQYAAAAIAAAAJAsBAAVmaXJzdJn9NjsAAAAEAwEAADUHAAAACAAAACQMAQAGc2Vjb25kmf02OwAAAAQMBDUJAAAABQAAAAMAAAA1CgAAAAQAAAALAAA1CwAAAAYAAAADAQAANQwAAAAIAAAAJAsBAAVmaXJzdJn9NjsAAAAEAwEAADUNAAAACAAAACQMAQAGc2Vjb25kmf02OwAAAAQMBDUPAAAABQAAAAQ1EAAAAAMAAAAC";

    /// <summary>The SDK output with a nonempty collection-valued item.</summary>
    private const string NonemptyFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUQAAAAAPkRlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uTmVzdGVkUGFyZW50IAwAAAhub25lbXB0eR8PAAAAAAAIQ2hpbGRyZW4dQgEAAAA8RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25OZXN0ZWRJdGVtHwwBAAEAAAVMYWJlbB1CAgAAADxEZWZlcnJlZEZpeHR1cmUuRGVmZXJyYWJsZUNvbnRlbnRCcmlkZ2VJbnRlZ3JhdGlvbk5lc3RlZE5vZGUfDAIAAgAABUxhYmVsA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANQMAAAACAAAAJXYAAAAmCQAAAAAAAAAAAwAAADUEAAAABAAAAAsAADUFAAAABgAAAAMBAAA1BgAAAAgAAAAkDAEABm5lc3RlZJn9NjsAAAADAgAANQcAAAAKAAAAJAsCAAV2YWx1ZZn9Nj0AAAAEBDUIAAAACQAAAAwENQoAAAAFAAAABDULAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the empty-item SDK output.</summary>
    private const string EmptyHash = "d0ac6958f9cfc32e3cd229e776c9adc9726c7f4ffc84b46e5462b8ab04cd76cb";

    /// <summary>The SHA-256 of the nonempty-item SDK output.</summary>
    private const string NonemptyHash = "b74c86b65ba219625efa85e2e2a36b6cb813f79a551293bd53e3925ad37767eb";

    /// <summary>The key for the nonempty resource.</summary>
    private const string NonemptyKey = "nonempty";

    /// <summary>The number of outer items per resource.</summary>
    private const int ItemCount = 2;

    /// <summary>Inserts empty collection-valued items lazily and retains list and item identity.</summary>
    /// <param name="nonshared">Whether the resource is nonshared.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CollectionValuedItemsAreInsertedLazilyAsync(bool nonshared)
    {
        DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.GetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions = 0;
        var bytes = Convert.FromBase64String(EmptyFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(EmptyHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : "shared";
        var first = (DeferredFixture.DeferrableContentBridgeIntegrationNestedParent)dictionary[resourceName]!;
        var second = (DeferredFixture.DeferrableContentBridgeIntegrationNestedParent)dictionary[resourceName]!;
        var expectedRoots = nonshared ? ItemCount : 1;
        await Assert.That(factory.Writers).IsEqualTo(expectedRoots);
        await Assert.That(factory.Roots.Count).IsEqualTo(expectedRoots);
        await Assert.That(ReferenceEquals(factory.Roots[0], first)).IsTrue();
        await Assert.That(ReferenceEquals(factory.Roots[expectedRoots - 1], second)).IsTrue();
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.Constructions).IsEqualTo(expectedRoots);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.GetterCalls).IsEqualTo(expectedRoots);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions).IsEqualTo(expectedRoots * ItemCount);
        await Assert.That(ReferenceEquals(first.OriginalChildren, first.Children)).IsTrue();
        await Assert.That(first.OriginalChildren.Count).IsEqualTo(ItemCount);
        await Assert.That(first.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(first.OriginalChildren[1].Label).IsEqualTo("second");
        await Assert.That(first.OriginalChildren[0].Count).IsEqualTo(0);
        await Assert.That(first.OriginalChildren[1].Count).IsEqualTo(0);
        await Assert.That(second.OriginalChildren.Count).IsEqualTo(ItemCount);
        await Assert.That(second.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(second.OriginalChildren[1].Label).IsEqualTo("second");
        await Assert.That(second.OriginalChildren[0].Count).IsEqualTo(0);
        await Assert.That(second.OriginalChildren[1].Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren[0], second.OriginalChildren[0])).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren[1], second.OriginalChildren[1])).IsEqualTo(!nonshared);
    }

    /// <summary>Inflates the SDK resource containing an implicit nested collection item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonemptyNestedCollectionInflatesLazilyAsync()
    {
        DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.GetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationNestedNode.Constructions = 0;
        var bytes = Convert.FromBase64String(NonemptyFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(NonemptyHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedNode.Constructions).IsEqualTo(0);
        var root = (DeferredFixture.DeferrableContentBridgeIntegrationNestedParent)dictionary[NonemptyKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(factory.Roots.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(factory.Roots[0], root)).IsTrue();
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedParent.GetterCalls).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedItem.Constructions).IsEqualTo(1);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationNestedNode.Constructions).IsEqualTo(1);
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        var item = root.OriginalChildren[0];
        await Assert.That(item.Label).IsEqualTo("nested");
        await Assert.That(item.Count).IsEqualTo(1);
        using var enumerator = item.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Label).IsEqualTo("value");
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(ReferenceEquals(dictionary[NonemptyKey], root)).IsTrue();
    }

    /// <summary>Loads the SDK dictionary through the supplied deferred writer factory.</summary>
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

    /// <summary>Records writer and root instances without changing writer behavior.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of writer requests.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets the inflated resource roots in order.</summary>
        internal List<object> Roots { get; } = [];

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferredFixture.DeferrableContentBridgeIntegrationNestedParent)
                {
                    Roots.Add(args.Instance);
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
