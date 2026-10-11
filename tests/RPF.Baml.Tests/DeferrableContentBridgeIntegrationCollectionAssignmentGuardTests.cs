// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks the SDK-compiled writable collection direct-assignment guard.</summary>
/// <remarks>The unchanged WPF SDK BAML fixture was generated on Fedora. Expectations are source-derived.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationCollectionAssignmentGuardTests
{
    /// <summary>The original SDK output for a first child assignable to its writable property.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUMAAAAAPURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uR3VhcmRQYXJlbnQgCQAABWd1YXJkHw8AAAAAAAhDaGlsZHJlbh1DAQAAAD1EZWZlcnJlZEZpeHR1cmUuRGVmZXJyYWJsZUNvbnRlbnRCcmlkZ2VJbnRlZ3JhdGlvbkd1YXJkQnVja2V0HwwBAAEAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADUDAAAAAgAAACVOAAAAJgkAAAAAAAAAAAMAAAA1BAAAAAQAAAAHAAA1BQAAAAYAAAADAQAANQYAAAAIAAAAJAwBAAZidWNrZXSZ/TY8AAAABAgENQgAAAAFAAAABDUJAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the original SDK output.</summary>
    private const string FixtureHash = "7ea9bf67e8b0680eea72b8cb7a6da6cd21f98d68181a2ca077ef0a1c6f9ba989";

    /// <summary>Does not replace direct assignment with implicit list insertion during preflight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyAssignableFirstChildFallsBackBeforeConstructionAsync()
    {
        DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.Constructions = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.GetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.SetterCalls = 0;
        DeferredFixture.DeferrableContentBridgeIntegrationGuardBucket.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.GetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardParent.SetterCalls).IsEqualTo(0);
        await Assert.That(DeferredFixture.DeferrableContentBridgeIntegrationGuardBucket.Constructions).IsEqualTo(0);
    }

    /// <summary>Loads an SDK-compiled dictionary through its deferred factory boundary.</summary>
    /// <param name="dictionary">The receiving resource dictionary.</param>
    /// <param name="stream">The compiled SDK output.</param>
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
