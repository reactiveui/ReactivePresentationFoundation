// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks SDK-compiled list replay through an explicit generic Add implementation.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationGenericOnlyTests
{
    /// <summary>Unmodified Microsoft WPF SDK compiled dictionary with two resource keys.</summary>
    /// <remarks>The SDK input declares the collection as IList of GenericOnlyNode.</remarks>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AQAAAI4AAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HScAAAAAIURlZmVycmVkRml4dHVyZS5HZW5lcmljT25seVBhcmVudCAKAAAGc2hhcmVkHwwAAAAAAAVMYWJlbB8PAQAAAAAIQ2hpbGRyZW4dJQEAAAAfRGVmZXJyZWRGaXh0dXJlLkdlbmVyaWNPbmx5Tm9kZR8MAgABAAAFTGFiZWwgDAEACHVuc2hhcmVkA/T9ADYVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADZXAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADaOAAAAJaQAAAAmCQAAAAAAAAAAJgkBAEgAAAAAAQMAAAA1AgAAAAYAAAAkCwAABWFmdGVymf02LQAAAAcBADY8AAAAAwEAADZeAAAAJAsCAAVmaXJzdJn9NnQAAAAECAQ2qQAAAAMAAAA1AwAAAAYAAAAkCwAABWFmdGVymf02QAAAAAcBADZPAAAAAwEAADZxAAAAJAsCAAVmaXJzdJn9NocAAAAECAQ2vAAAAAQ1BAAAAAMAAAAC";

    /// <summary>The SHA-256 of the compiler output.</summary>
    private const string FixtureHash = "2c4a2406735b968855822047fe6f0d825f00939488b72f3db03ecf5b0545c6aa";

    /// <summary>The number of resource lookups.</summary>
    private const int LookupCount = 2;

    /// <summary>Inflates shared and unshared generic-only collections lazily.</summary>
    /// <param name="unshared">Whether the resource disables sharing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitGenericAddRetainsCollectionAsync(bool unshared)
    {
        GenericOnlyParent.Constructions = 0;
        GenericOnlyParent.GetterCalls = 0;
        GenericOnlyParent.SetterCalls = 0;
        GenericOnlyNode.Constructions = 0;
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
        await Assert.That(GenericOnlyParent.Constructions).IsEqualTo(0);
        await Assert.That(GenericOnlyParent.GetterCalls).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(0);
        var resourceName = unshared ? "unshared" : "shared";
        var first = (GenericOnlyParent)dictionary[resourceName]!;
        var second = (GenericOnlyParent)dictionary[resourceName]!;
        var expected = unshared ? LookupCount : 1;
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(GenericOnlyParent.Constructions).IsEqualTo(expected);
        await Assert.That(GenericOnlyParent.GetterCalls).IsEqualTo(expected);
        await Assert.That(GenericOnlyParent.SetterCalls).IsEqualTo(0);
        await Assert.That(GenericOnlyNode.Constructions).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!unshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!unshared);
        await VerifyResourceAsync(first);
        await VerifyResourceAsync(second);
    }

    /// <summary>Checks item contents, original collection identity and explicit Add calls.</summary>
    /// <param name="resource">The inflated resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyResourceAsync(GenericOnlyParent resource)
    {
        await Assert.That(ReferenceEquals(resource.Children, resource.OriginalChildren)).IsTrue();
        await Assert.That(resource.OriginalChildren.AddCalls).IsEqualTo(1);
        await Assert.That(resource.OriginalChildren.Count).IsEqualTo(1);
        await Assert.That(resource.OriginalChildren[0].Label).IsEqualTo("first");
        await Assert.That(resource.Label).IsEqualTo("after");
    }

    /// <summary>Loads the unmodified compiled dictionary using the supplied writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The SDK-compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts requests for real deferred writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the writer request count.</summary>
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
