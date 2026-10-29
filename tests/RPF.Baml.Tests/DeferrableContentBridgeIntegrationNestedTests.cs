// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Exercises SDK-compiled nested property records through the deferred bridge.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationNestedTests
{
    // Compiled with Microsoft WPF SDK net10.0-windows on Linux from a ResourceDictionary
    // containing shared and x:Shared="False" NestedNode entries. The shared entry has
    // explicit Child properties at two levels. SHA-256 identifies the unmodified stream.
    /// <summary>The unmodified SDK-compiled nested dictionary.</summary>
    private const string Fixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEd" +
        "Y2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9" +
        "bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1" +
        "YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJs" +
        "aWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFk" +
        "MzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HSAAAAAAGkRlZmVycmVk" +
        "Rml4dHVyZS5OZXN0ZWROb2RlIAoAAAZzaGFyZWQfDAAAAAAABUxhYmVsHwwBAAAAAAVDaGlsZCAMAQAIdW5zaGFyZWQD9P0ANhUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0" +
        "LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANlcA" +
        "AAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANo4AAAAl7AAAACYJAAAAAAAAAAAmCQEAiQAAAAABAwAAADUCAAAABAAAACQKAAAEcm9vdJn9NiQAAAAHAQA1" +
        "AwAAAAYAAAADAAAANQQAAAAIAAAAJAsAAAVjaGlsZJn9NhkAAAAHAQA1BQAAAAoAAAADAAAANiIAAAAkEAAACmdyYW5kY2hpbGSZ/TYzAAAABAgENQYAAAAJAAAACAQ1CAAAAAUAAAAD" +
        "AAAANQkAAAAEAAAAJAoAAARyb290mf02NwAAAAcBADUKAAAABgAAAAMAAAA2HgAAACQLAAAFY2hpbGSZ/TYvAAAABAgENQsAAAAFAAAABDUMAAAAAwAAAAI=";

    /// <summary>The SDK-compiled dictionary with distinct parent and child types.</summary>
    private const string MixedFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEd" +
        "Y2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9" +
        "bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1" +
        "YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJs" +
        "aWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFk" +
        "MzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HSIAAAAAHERlZmVycmVk" +
        "Rml4dHVyZS5OZXN0ZWRQYXJlbnQgCQAABW1peGVkHwwAAAAAAAVDaGlsZB0gAQAAABpEZWZlcnJlZEZpeHR1cmUuTmVzdGVkTm9kZR8MAQABAAAFTGFiZWwfDAIAAAAABUxhYmVsA/T9" +
        "ADYVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29m" +
        "dC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADZXAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADaOAAAAJV4AAAAmCQAAAAAAAAAAAwAAADUCAAAA" +
        "BAAAAAcAADUDAAAABgAAAAMBAAA2IAAAACQLAQAFY2hpbGSZ/TYxAAAABAgkCwIABWFmdGVymf01BAAAAD8AAAAENQUAAAAFAAAABDUGAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the nested dictionary bytes.</summary>
    private const string FixtureHash = "2e6816cfbfa33e2fd62e59b704daa2101705a726c2c59c925e4d1a724619a5e1";

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The nonshared resource key.</summary>
    private const string UnsharedKey = "unshared";

    /// <summary>The nested child label.</summary>
    private const string ChildLabel = "child";

    /// <summary>The nested grandchild label.</summary>
    private const string GrandchildLabel = "grandchild";

    /// <summary>The number of objects in the shared resource.</summary>
    private const int Three = 3;

    /// <summary>The total number of objects after both nonshared lookups.</summary>
    private const int Seven = 7;

    /// <summary>The BAML element closing record.</summary>
    private const byte ElementEndRecord = 4;

    /// <summary>An invalid BAML element flags value.</summary>
    private const byte InvalidElementFlags = 4;

    /// <summary>The nested element flags byte in the compiled document.</summary>
    private const int NestedElementFlags = 956;

    /// <summary>The inner complex property closing record.</summary>
    private const int InnerPropertyEnd = 1027;

    /// <summary>The outer complex property closing record.</summary>
    private const int OuterPropertyEnd = 1038;

    /// <summary>Preserves nested values and both sharing modes without constructing during load.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedFactoryBuildsNestedValuesLazilyAsync()
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(dictionary.Contains(SharedKey)).IsTrue();
        await Assert.That(dictionary.Contains(UnsharedKey)).IsTrue();
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);

        var shared = (DeferredFixture.NestedNode)dictionary[SharedKey]!;
        var again = dictionary[SharedKey];
        await Assert.That(ReferenceEquals(shared, again)).IsTrue();
        await Assert.That(shared.Label).IsEqualTo("root");
        await Assert.That(shared.Child!.Label).IsEqualTo(ChildLabel);
        await Assert.That(shared.Child.Child!.Label).IsEqualTo(GrandchildLabel);
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(Three);
        await Assert.That(factory.Writers).IsEqualTo(1);

        var first = (DeferredFixture.NestedNode)dictionary[UnsharedKey]!;
        var second = (DeferredFixture.NestedNode)dictionary[UnsharedKey]!;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first.Child, second.Child)).IsFalse();
        await Assert.That(first.Child!.Label).IsEqualTo(ChildLabel);
        await Assert.That(second.Child!.Label).IsEqualTo(ChildLabel);
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(Seven);
        await Assert.That(factory.Writers).IsEqualTo(Three);
    }

    /// <summary>Accepts the native runtime-name flag on a nested StartObject.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRuntimeNameFlagUsesSuppliedFactoryAsync()
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        bytes[NestedElementFlags] = 1;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
        var value = (DeferredFixture.NestedNode)dictionary[SharedKey]!;
        await Assert.That(value.Child!.Child!.Label).IsEqualTo(GrandchildLabel);
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(Three);
    }

    /// <summary>Restores the correct owner after a differently typed child property is closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReturnsToParentOwnerAfterNestedObjectAsync()
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(Convert.FromBase64String(MixedFixture)))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
        var value = (DeferredFixture.NestedParent)dictionary["mixed"]!;
        await Assert.That(value.Child!.Label).IsEqualTo(ChildLabel);
        await Assert.That(value.Label).IsEqualTo("after");
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(1);
    }

    /// <summary>Uses the public production loader for the same nested compiled document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProductionLoaderRetainsNestedValuesAfterStreamDisposalAsync()
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using (var stream = new MemoryStream(Convert.FromBase64String(Fixture)))
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }

        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
        var value = (DeferredFixture.NestedNode)dictionary[SharedKey]!;
        await Assert.That(value.Child!.Child!.Label).IsEqualTo(GrandchildLabel);
        await Assert.That(ReferenceEquals(value, dictionary[SharedKey])).IsTrue();
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(Three);
    }

    /// <summary>Rejects malformed closure of either real nested complex-property scope.</summary>
    /// <param name="offset">The original property end record.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InnerPropertyEnd)]
    [Arguments(OuterPropertyEnd)]
    public async Task RejectsMalformedNestedPropertyClosureAsync(int offset)
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        bytes[offset] = ElementEndRecord; // ElementEnd is not a matching PropertyComplexEnd.
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using var stream = new MemoryStream(bytes);
        await Assert.That(() => new BamlComponentLoader().Load(dictionary, stream)).Throws<InvalidDataException>();
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Rejects invalid nested element flags without constructing resource objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsInvalidNestedElementFlagsAsync()
    {
        DeferredFixture.NestedNode.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        bytes[NestedElementFlags] = InvalidElementFlags;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using var stream = new MemoryStream(bytes);
        await Assert.That(() => new BamlComponentLoader().Load(dictionary, stream)).Throws<InvalidDataException>();
        await Assert.That(DeferredFixture.NestedNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Supplies an enclosing factory at the production compiled-document boundary.</summary>
    /// <param name="dictionary">The target dictionary.</param>
    /// <param name="stream">The original compiled document.</param>
    /// <param name="factory">The supplied object writer factory.</param>
    private static void LoadWithFactory(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", throwOnError: true)!;
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts writer requests while supplying real XAML writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of constructed resource writers.</summary>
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
