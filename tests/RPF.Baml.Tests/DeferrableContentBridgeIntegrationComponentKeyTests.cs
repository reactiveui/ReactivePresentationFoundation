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

/// <summary>Checks named component resource keys in deferred SDK-compiled dictionaries.</summary>
/// <remarks>The SDK bytes are authenticated before their local assembly identity is relocated to the test assembly.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationComponentKeyTests
{
    /// <summary>The authenticated SDK output containing one named component resource key.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZR8MAAAAAAAFTGFiZWwfGwEAof8AFFR5cGVJblRhcmdldEFzc2VtYmx5HxECAKH/AApSZXNvdXJjZUlkA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANjkAAAAlQAAAACih/wAAAAAAAAA1AwAAADkAAAAiAQAAACQLAgAFVG9rZW6Z/SkDAAAANgMAAAAkCwAABW5hbWVkmf02vgAAAAQENQQAAAADAAAAAg==";

    /// <summary>The SHA-256 of the SDK output.</summary>
    private const string FixtureHash = "bc2aa9450138959775e3f5ad36ab19cf6f0dfb4ed73edbc3144b672574c264fa";

    /// <summary>The identifier in the compiled component key.</summary>
    private const string ResourceId = "Token";

    /// <summary>The lazily loaded value label.</summary>
    private const string ValueLabel = "named";

    /// <summary>Resolves an SDK key by an equal separately constructed key using the built-in factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInFactoryInstallsEqualKeyAndLoadsValueLazilyAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, null);
            }

            var key = new ComponentResourceKey(typeof(DeferrableContentBridgeIntegrationResourceProbe), ResourceId);
            await Assert.That(dictionary.Count).IsEqualTo(1);
            await Assert.That(dictionary.ContainsKey(key)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(state.ValueSetters).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[key]!;
            await Assert.That(value.Label).IsEqualTo(ValueLabel);
            await Assert.That(ReferenceEquals(dictionary[key], value)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
            await Assert.That(state.ValueSetters).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Passes null settings to a supplied key writer and preserves the produced key instance.</summary>
    /// <param name="skipRoot">Whether the supplied writer returns the root markup extension directly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SuppliedFactoryCreatesComponentKeyBeforeLazyValueAsync(bool skipRoot)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory(skipRoot);
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(factory.KeyWriter).IsNotNull();
            var key = (ComponentResourceKey)factory.KeyWriter!.Result;
            await Assert.That(key.TypeInTargetAssembly).IsEqualTo(typeof(DeferrableContentBridgeIntegrationResourceProbe));
            await Assert.That(key.ResourceId).IsEqualTo(ResourceId);
            foreach (var stored in dictionary.Keys)
            {
                await Assert.That(ReferenceEquals(stored, key)).IsTrue();
            }

            var equivalent = new ComponentResourceKey(typeof(DeferrableContentBridgeIntegrationResourceProbe), ResourceId);
            await Assert.That(dictionary.Count).IsEqualTo(1);
            await Assert.That(dictionary.ContainsKey(equivalent)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[equivalent]!;
            await Assert.That(value.Label).IsEqualTo(ValueLabel);
            await Assert.That(ReferenceEquals(dictionary[equivalent], value)).IsTrue();
            await Assert.That(factory.ValueWriters).IsEqualTo(1);
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
            await Assert.That(state.ValueSetters).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects an equal key while preserving the already installed value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateEqualComponentKeyLeavesExistingValueAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var key = new ComponentResourceKey(typeof(DeferrableContentBridgeIntegrationResourceProbe), ResourceId);
            var existing = new object();
            dictionary.Add(key, existing);
            var factory = new RecordingFactory(true);
            await using var stream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<ArgumentException>();
            await Assert.That(ReferenceEquals(dictionary[key], existing)).IsTrue();
            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects sourced content before requesting the component key writer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceRejectsComponentKeyBeforeWriterAsync()
    {
        var source = new Uri("https://example.test/component-resource-key-source.xaml");
        ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
        var dictionary = new DictionaryRoot { Source = source };
        var factory = new RecordingFactory(true);
        await using var stream = new MemoryStream(GetSdkFixture(), false);
        var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
        await Assert.That(factory.KeyWriters).IsEqualTo(0);
        await Assert.That(factory.ValueWriters).IsEqualTo(0);
    }

    /// <summary>Rejects an external type identity even when its full name collides with a local type.</summary>
    /// <remarks>Only the key's synthetic type record points to the SDK's PresentationCore assembly ID.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalAssemblyKeyTypeDoesNotResolveToSameNamedLocalTypeAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var factory = new RecordingFactory(true);
            await using var stream = new MemoryStream(UseExternalKeyType(GetSdkFixture()), false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Decodes and authenticates the SDK output.</summary>
    /// <returns>The unchanged compiler bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return RelocateLocalAssembly(bytes);
    }

    /// <summary>Replaces the SDK assembly identity with the test component's actual identity.</summary>
    /// <param name="bytes">The authenticated SDK document.</param>
    /// <returns>The document with its local assembly record relocated.</returns>
    private static byte[] RelocateLocalAssembly(byte[] bytes)
    {
        var marker = Convert.FromHexString("1C4200003E466978747572652C");
        var offset = UniqueOffset(bytes, marker);
        const int originalLength = 67;
        const int recordOverhead = 5;
        const int lengthOffset = 1;
        const int stringLengthOffset = 4;
        const byte assemblyInfoRecord = 0x1c;
        const int twoByteLengthThreshold = 128;
        var identity = Encoding.UTF8.GetBytes(typeof(DictionaryRoot).Assembly.FullName!);
        if (identity.Length + recordOverhead - 1 >= twoByteLengthThreshold)
        {
            throw new InvalidDataException("The test assembly identity requires a longer record length.");
        }

        var result = new byte[bytes.Length - originalLength + recordOverhead + identity.Length];
        bytes.AsSpan(0, offset).CopyTo(result);
        result[offset] = assemblyInfoRecord;
        result[offset + lengthOffset] = (byte)(identity.Length + recordOverhead - 1);
        result[offset + stringLengthOffset] = (byte)identity.Length;
        identity.CopyTo(result, offset + recordOverhead);
        bytes.AsSpan(offset + originalLength).CopyTo(result.AsSpan(offset + recordOverhead + identity.Length));
        return result;
    }

    /// <summary>Adds a same-named external type record and points only the key at it.</summary>
    /// <param name="bytes">The relocated SDK document.</param>
    /// <returns>The synthetic external-assembly collision document.</returns>
    private static byte[] UseExternalKeyType(byte[] bytes)
    {
        var typeMarker = Convert.FromHexString("1D45000000003F4465666572726564466978747572652E");
        var keyMarker = Convert.FromHexString("2201000000240B020005546F6B656E");
        var typeOffset = UniqueOffset(bytes, typeMarker);
        const int typeRecordLength = 70;
        const int typeIdOffset = 2;
        const int assemblyIdOffset = 4;
        const int keyTypeOffset = 3;
        const byte externalId = 1;
        var insert = typeOffset + typeRecordLength;
        var result = new byte[bytes.Length + typeRecordLength];
        bytes.AsSpan(0, insert).CopyTo(result);
        bytes.AsSpan(typeOffset, typeRecordLength).CopyTo(result.AsSpan(insert));
        result[insert + typeIdOffset] = externalId;
        result[insert + assemblyIdOffset] = externalId;
        bytes.AsSpan(insert).CopyTo(result.AsSpan(insert + typeRecordLength));
        var keyOffset = UniqueOffset(result, keyMarker);
        result[keyOffset + keyTypeOffset] = externalId;
        return result;
    }

    /// <summary>Finds exactly one authenticated SDK record marker.</summary>
    /// <param name="bytes">The document being inspected.</param>
    /// <param name="marker">The record marker.</param>
    /// <returns>The marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK record marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary with an optional deferred writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The supplied writer factory, or null to use the built-in factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory? factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        if (factory is not null)
        {
            type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        }

        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Observes the null-settings key request and the later value writer.</summary>
    /// <param name="skipRoot">Whether the key writer returns its root markup extension.</param>
    private sealed class RecordingFactory(bool skipRoot) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the requested key writer.</summary>
        internal XamlObjectWriter? KeyWriter { get; private set; }

        /// <summary>Gets the number of null-settings key requests.</summary>
        internal int KeyWriters { get; private set; }

        /// <summary>Gets the number of deferred value requests.</summary>
        internal int ValueWriters { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            if (settings is not null)
            {
                ValueWriters++;
                return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
            }

            KeyWriters++;
            KeyWriter = new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), new XamlObjectWriterSettings { SkipProvideValueOnRoot = skipRoot });
            return KeyWriter;
        }
    }
}
