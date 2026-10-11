// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks deferred x:Null values and their destination markup receiver.</summary>
/// <remarks>The SDK bytes are authenticated before synthetic fixture-type and optional flag relocations.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationNullTests
{
    /// <summary>The unchanged SDK output with a direct x:Null property value.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZSAKAAAGdGFyZ2V0HxAAAAAAAAlSZWZlcmVuY2UD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACUmAAAAJgkAAAAAAAAAAAMAAAA1AwAAAAMAAAAHAAA2SAAAAANa/gAECAQENQQAAAADAAAAAg==";

    /// <summary>The SHA-256 of the SDK output.</summary>
    private const string FixtureHash = "ffe07b3e5b8cb50a00ae5b77bc5f801318057af56037c361ae5ffb337e1d50ef";

    /// <summary>The resource key in the SDK output.</summary>
    private const string ResourceKey = "target";

    /// <summary>The expected count of independent nonshared values.</summary>
    private const int UnsharedCount = 2;

    /// <summary>Supplies a nested x:Null to the destination receiver before any assignment.</summary>
    /// <param name="handled">Whether the receiver handles the extension.</param>
    /// <param name="nonshared">Whether synthetic key flags disable value caching.</param>
    /// <param name="elementFlags">The synthetic NullExtension element flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 0)]
    [Arguments(true, false, 0)]
    [Arguments(false, true, 0)]
    [Arguments(false, false, 1)]
    public async Task NullExtensionUsesReceiverAndLazyWriterAsync(bool handled, bool nonshared, byte elementFlags)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var factory = new RecordingFactory(handled);
            var dictionary = new DictionaryRoot();
            await using (var stream = new MemoryStream(GetFixture(nonshared, elementFlags), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var first = (DeferrableContentBridgeIntegrationNullProbe)dictionary[ResourceKey]!;
            var second = (DeferrableContentBridgeIntegrationNullProbe)dictionary[ResourceKey]!;
            var expected = nonshared ? UnsharedCount : 1;
            await Assert.That(factory.Writers).IsEqualTo(expected);
            await Assert.That(state.ValueConstructions).IsEqualTo(expected);
            await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
            await CheckDestination(first, handled);
            if (nonshared)
            {
                await CheckDestination(second, handled);
                await Assert.That(ReferenceEquals(first.InitialReference, second.InitialReference)).IsFalse();
            }
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Retains the built-in deferred writer path for a direct x:Null value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInWriterAppliesNullLazilyAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            await using (var stream = new MemoryStream(GetFixture(false, 0), false))
            {
                Load(dictionary, stream, null);
            }

            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationNullProbe)dictionary[ResourceKey]!;
            await CheckDestination(value, false);
            await Assert.That(ReferenceEquals(dictionary[ResourceKey], value)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects synthetic retrieved-object flags before constructing or writing a value.</summary>
    /// <param name="flags">The unsupported nested element flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    public async Task RetrievedNullElementFlagsRemainUnsupportedAsync(byte flags)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var factory = new RecordingFactory(false);
            await using var stream = new MemoryStream(GetFixture(false, flags), false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Checks the receiver, live provider and handled or unhandled assignment.</summary>
    /// <param name="target">The deferred destination instance.</param>
    /// <param name="handled">Whether the receiver handled the extension.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckDestination(DeferrableContentBridgeIntegrationNullProbe target, bool handled)
    {
        await Assert.That(target.MarkupCalls).IsEqualTo(1);
        await Assert.That(target.MarkupValue).IsTypeOf<NullExtension>();
        await Assert.That(target.MarkupMember!.Name).IsEqualTo(nameof(DeferrableContentBridgeIntegrationNullProbe.Reference));
        await Assert.That(ReferenceEquals(target.ServiceTarget, target)).IsTrue();
        await Assert.That(target.ServiceProperty).IsEqualTo(typeof(DeferrableContentBridgeIntegrationNullProbe).GetProperty(
            nameof(DeferrableContentBridgeIntegrationNullProbe.Reference)));
        await Assert.That(target.InitialReference).IsNotNull();
        await Assert.That(target.ReferenceSetterCalls).IsEqualTo(handled ? 0 : 1);
        if (handled)
        {
            await Assert.That(ReferenceEquals(target.Reference, target.InitialReference)).IsTrue();
            return;
        }

        await Assert.That(target.Reference).IsNull();
    }

    /// <summary>Authenticates the SDK output and applies documented bounded protocol mutations.</summary>
    /// <param name="nonshared">Whether to request an unshared resource.</param>
    /// <param name="flags">The NullExtension element flags.</param>
    /// <returns>The independent test document.</returns>
    private static byte[] GetFixture(bool nonshared, byte flags)
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        var relocated = RelocateFixtureType(bytes);
        if (nonshared)
        {
            var section = UniqueOffset(relocated, Convert.FromHexString("252600000026090000000000000000"));
            const int sharedSetOffset = 14;
            relocated[section + sharedSetOffset] = 1;
        }

        var element = UniqueOffset(relocated, Convert.FromHexString("035AFE000408"));
        const int flagsOffset = 3;
        relocated[element + flagsOffset] = flags;
        return relocated;
    }

    /// <summary>Relocates only the SDK resource TypeInfo to the separate observing fixture type.</summary>
    /// <param name="bytes">The authenticated SDK document.</param>
    /// <returns>The synthetic fixture-type-relocated document.</returns>
    private static byte[] RelocateFixtureType(byte[] bytes)
    {
        var offset = UniqueOffset(bytes, Convert.FromHexString("1D45000000003F4465666572726564466978747572652E"));
        var name = Encoding.UTF8.GetBytes(typeof(DeferrableContentBridgeIntegrationNullProbe).FullName!);
        const int originalLength = 70;
        const int recordOverhead = 7;
        const int sizeOffset = 1;
        const int nameLengthOffset = 6;
        const int twoByteLengthThreshold = 128;
        if (name.Length + recordOverhead - 1 >= twoByteLengthThreshold)
        {
            throw new InvalidDataException("The fixture type name requires a longer record length.");
        }

        var result = new byte[bytes.Length - originalLength + recordOverhead + name.Length];
        bytes.AsSpan(0, offset + recordOverhead).CopyTo(result);
        result[offset + sizeOffset] = (byte)(name.Length + recordOverhead - 1);
        result[offset + nameLengthOffset] = (byte)name.Length;
        name.CopyTo(result, offset + recordOverhead);
        bytes.AsSpan(offset + originalLength).CopyTo(result.AsSpan(offset + recordOverhead + name.Length));
        return result;
    }

    /// <summary>Finds one unique authenticated SDK record marker.</summary>
    /// <param name="bytes">The bytes to inspect.</param>
    /// <param name="marker">The expected marker.</param>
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
    /// <param name="dictionary">The destination dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The supplied deferred writer factory.</param>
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

    /// <summary>Configures the instance receiver and counts deferred value writers.</summary>
    /// <param name="handled">Whether the receiver handles the nested extension.</param>
    private sealed class RecordingFactory(bool handled) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of value writer requests.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new() { SkipProvideValueOnRoot = true };

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferrableContentBridgeIntegrationNullProbe target)
                {
                    target.HandleNull = handled;
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
