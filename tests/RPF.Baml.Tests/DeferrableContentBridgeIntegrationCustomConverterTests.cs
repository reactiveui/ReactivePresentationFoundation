// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks deferred SDK properties carrying raw-string and unsupported converter identifiers.</summary>
/// <remarks>The original SDK bytes are authenticated before documented fixture identity and protocol mutations.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationCustomConverterTests
{
    /// <summary>The unchanged SDK output carrying a custom converter identifier.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQAAAPFR5cGVzLCBWZXJzaW9uPTEuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49bnVsbBtALGNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlO2Fzc2VtYmx5PVR5cGVzD0RlZmVycmVkRml4dHVyZQAANQEAAACOAAAAHFgBAFRQcmVzZW50YXRpb25Db3JlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcXQIAWVByZXNlbnRhdGlvbkZyYW1ld29yaywgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HGYDAGJTeXN0ZW0uV2luZG93cy5Db250cm9scy5SaWJib24sIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49Yjc3YTVjNTYxOTM0ZTA4ORxTBABPV2luZG93c0Jhc2UsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxTBQBPU3lzdGVtLlhhbWwsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49Yjc3YTVjNTYxOTM0ZTA4OR0kAAAAAB5EZWZlcnJlZEZpeHR1cmUuQ29udmVydGVyUHJvYmUgCgAABnRhcmdldB8MAAAAAAAFVmFsdWUdKgEAAAAkRGVmZXJyZWRGaXh0dXJlLkN1c3RvbVZhbHVlQ29udmVydGVyA/T9ADYVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADZXAAAAFDYFbG9jYWwsY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmU7YXNzZW1ibHk9VHlwZXMAADaOAAAAJTcAAAAmCQAAAAAAAAAAAwAAADUCAAAABAAAACQZAAATYXV0aGVudGljYXRlZC12YWx1ZQEANigAAAAEBDUDAAAAAwAAAAI=";

    /// <summary>The SDK output's SHA-256.</summary>
    private const string FixtureHash = "c1b003963bbcb8a719cc40c5da9d7d2edba59a6bbe5f3e3a43d116977ec26736";

    /// <summary>The original SDK property text.</summary>
    private const string InputText = "authenticated-value";

    /// <summary>The SDK resource key.</summary>
    private const string ResourceKey = "target";

    /// <summary>The number of nonshared lookups.</summary>
    private const int LookupCount = 2;

    /// <summary>Passes the original string to the writer and converts only when the resource is requested.</summary>
    /// <param name="converterId">The original or synthetic converter ID.</param>
    /// <param name="nonshared">Whether synthetic key flags disable resource caching.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, false)]
    [Arguments(0, false)]
    [Arguments(32_767, false)]
    [Arguments(1, true)]
    [Arguments(-1, false)]
    [Arguments(-2, false)]
    [Arguments(-32_768, false)]
    [Arguments(-615, false)]
    public async Task RawStringConverterIdLeavesConversionToLazyWriterAsync(int converterId, bool nonshared)
    {
        var state = new DeferrableContentBridgeIntegrationCustomConverterState();
        var previous = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        DeferrableContentBridgeIntegrationCustomConverterState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(GetFixture(converterId, nonshared), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ProbeConstructions).IsEqualTo(0);
            await Assert.That(state.ConverterConstructions).IsEqualTo(0);
            await Assert.That(state.Conversions).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            var first = (DeferrableContentBridgeIntegrationCustomConverterProbe)dictionary[ResourceKey]!;
            var second = (DeferrableContentBridgeIntegrationCustomConverterProbe)dictionary[ResourceKey]!;
            var expected = nonshared ? LookupCount : 1;
            await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
            await Assert.That(factory.Writers).IsEqualTo(expected);
            await Assert.That(factory.Values.Count).IsEqualTo(expected);
            await Assert.That(state.ProbeConstructions).IsEqualTo(expected);
            await Assert.That(state.Conversions).IsEqualTo(expected);
            await Assert.That(state.SetterCalls).IsEqualTo(expected);
            await Assert.That(first.Value!.Text).IsEqualTo(InputText);
            await Assert.That(second.Value!.Text).IsEqualTo(InputText);
            await Assert.That(state.Input).IsEqualTo(InputText);
            foreach (var raw in factory.Values)
            {
                await Assert.That(raw).IsEqualTo(InputText);
            }

            await CheckContext(state, second);
        }
        finally
        {
            DeferrableContentBridgeIntegrationCustomConverterState.Current = previous;
        }
    }

    /// <summary>Passes the SDK string directly to an object member for the StringConverter identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringConverterIdDoesNotReplaceObjectMemberMetadataAsync()
    {
        const int stringConverterId = -615;
        var state = new DeferrableContentBridgeIntegrationCustomConverterState();
        var previous = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        DeferrableContentBridgeIntegrationCustomConverterState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            var bytes = GetFixtureForType(stringConverterId, false, typeof(DeferrableContentBridgeIntegrationCustomConverterObjectProbe));
            await using (var stream = new MemoryStream(bytes, false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ProbeConstructions).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationCustomConverterObjectProbe)dictionary[ResourceKey]!;
            await Assert.That(value.Value).IsEqualTo(InputText);
            await Assert.That(factory.Values.Count).IsEqualTo(1);
            await Assert.That(ReferenceEquals(value.Value, factory.Values[0])).IsTrue();
            await Assert.That(state.ProbeConstructions).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Conversions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationCustomConverterState.Current = previous;
        }
    }

    /// <summary>Leaves selected negative converter identifiers outside the bounded replay cohort.</summary>
    /// <param name="converterId">The synthetic converter ID excluded from this cohort.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-315)]
    [Arguments(-757)]
    [Arguments(-195)]
    public async Task ExcludedNegativeConverterFallsBackBeforeConstructionAsync(int converterId)
    {
        var state = new DeferrableContentBridgeIntegrationCustomConverterState();
        var previous = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        DeferrableContentBridgeIntegrationCustomConverterState.Current = state;
        try
        {
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetFixture(converterId, false), false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ProbeConstructions).IsEqualTo(0);
            await Assert.That(state.ConverterConstructions).IsEqualTo(0);
            await Assert.That(state.Conversions).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationCustomConverterState.Current = previous;
        }
    }

    /// <summary>Preserves converter failure identity and leaves the failed deferred value uninflated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterFailureOccursOnlyDuringInflationAndRemainsFailedAsync()
    {
        var failure = new InvalidOperationException("distinct custom converter failure");
        var state = new DeferrableContentBridgeIntegrationCustomConverterState { Failure = failure };
        var previous = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        DeferrableContentBridgeIntegrationCustomConverterState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(GetFixture(1, false), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ConverterConstructions).IsEqualTo(0);
            var error = await Assert.That(() => _ = dictionary[ResourceKey]).Throws<Exception>();
            await Assert.That(ContainsException(error, failure)).IsTrue();
            await Assert.That(state.ProbeConstructions).IsEqualTo(1);
            await Assert.That(state.Conversions).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(factory.Values[0]).IsEqualTo(InputText);
            await Assert.That(dictionary[ResourceKey]).IsNull();
            await Assert.That(state.ProbeConstructions).IsEqualTo(1);
            await Assert.That(state.Conversions).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            await Assert.That(factory.Writers).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationCustomConverterState.Current = previous;
        }
    }

    /// <summary>Checks the original conversion context and its live target services.</summary>
    /// <param name="state">The test observations.</param>
    /// <param name="target">The instance being populated.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckContext(
        DeferrableContentBridgeIntegrationCustomConverterState state,
        DeferrableContentBridgeIntegrationCustomConverterProbe target)
    {
        await Assert.That(state.Context).IsNotNull();
        await Assert.That(state.Context!.Instance).IsNull();
        await Assert.That(state.Context.PropertyDescriptor).IsNull();
        await Assert.That(state.Context.Container).IsNull();
        await Assert.That(state.Culture).IsEqualTo(CultureInfo.InvariantCulture);
        await Assert.That(ReferenceEquals(state.Target, target)).IsTrue();
        await Assert.That(state.TargetProperty).IsEqualTo(typeof(DeferrableContentBridgeIntegrationCustomConverterProbe).GetProperty(
            nameof(DeferrableContentBridgeIntegrationCustomConverterProbe.Value)));
    }

    /// <summary>Finds the distinct converter failure in an exception chain.</summary>
    /// <param name="error">The outer failure.</param>
    /// <param name="expected">The original failure instance.</param>
    /// <returns>Whether the failure is present.</returns>
    private static bool ContainsException(Exception? error, Exception expected)
    {
        for (var current = error; current is not null; current = current.InnerException)
        {
            if (ReferenceEquals(current, expected))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Authenticates and relocates the SDK fixture, then applies optional synthetic protocol fields.</summary>
    /// <param name="converterId">The serialized converter ID.</param>
    /// <param name="nonshared">Whether to make the deferred resource unshared.</param>
    /// <returns>The independent test document.</returns>
    private static byte[] GetFixture(int converterId, bool nonshared) =>
        GetFixtureForType(converterId, nonshared, typeof(DeferrableContentBridgeIntegrationCustomConverterProbe));

    /// <summary>Authenticates and relocates the SDK fixture to the requested observing type.</summary>
    /// <param name="converterId">The serialized converter ID.</param>
    /// <param name="nonshared">Whether to make the deferred resource unshared.</param>
    /// <param name="ownerType">The local destination fixture type.</param>
    /// <returns>The independent test document.</returns>
    private static byte[] GetFixtureForType(int converterId, bool nonshared, Type ownerType)
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK converter fixture changed.");
        }

        var relocated = RelocateMetadata(bytes, ownerType);
        var property = UniqueOffset(relocated, Convert.FromHexString("241900001361757468656E746963617465642D76616C7565"));
        const int textOffset = 5;
        var idOffset = property + textOffset + Encoding.UTF8.GetByteCount(InputText);
        BinaryPrimitives.WriteInt16LittleEndian(relocated.AsSpan(idOffset), checked((short)converterId));
        if (nonshared)
        {
            var section = UniqueOffset(relocated, Convert.FromHexString("253700000026090000000000000000"));
            const int sharedSetOffset = 14;
            relocated[section + sharedSetOffset] = 1;
        }

        return relocated;
    }

    /// <summary>Relocates the SDK owner type and its assembly to the observing test fixture.</summary>
    /// <param name="bytes">The authenticated SDK output.</param>
    /// <param name="ownerType">The observing destination type.</param>
    /// <returns>The fixture with its assembly, owner type and converter type records relocated.</returns>
    private static byte[] RelocateMetadata(byte[] bytes, Type ownerType)
    {
        var assembly = UniqueOffset(bytes, Convert.FromHexString("1C4000003C54797065732C"));
        var identity = Encoding.UTF8.GetBytes(typeof(DictionaryRoot).Assembly.FullName!);
        const int originalAssemblyLength = 65;
        const int assemblyOverhead = 5;
        var relocated = ReplaceRecord(bytes, assembly, originalAssemblyLength, assemblyOverhead, identity);
        var type = UniqueOffset(relocated, Convert.FromHexString("1D24000000001E4465666572726564466978747572652E"));
        var name = Encoding.UTF8.GetBytes(ownerType.FullName!);
        const int originalTypeLength = 37;
        const int typeOverhead = 7;
        relocated = ReplaceRecord(relocated, type, originalTypeLength, typeOverhead, name);
        var converter = UniqueOffset(relocated, Convert.FromHexString("1D2A01000000244465666572726564466978747572652E"));
        var converterName = Encoding.UTF8.GetBytes(typeof(DeferrableContentBridgeIntegrationCustomValueConverter).FullName!);
        const int originalConverterLength = 43;
        return ReplaceRecord(relocated, converter, originalConverterLength, typeOverhead, converterName);
    }

    /// <summary>Rewrites one bounded metadata record while retaining its identifier and assembly fields.</summary>
    /// <param name="bytes">The input document.</param>
    /// <param name="offset">The original record offset.</param>
    /// <param name="originalLength">The original record length including its kind.</param>
    /// <param name="overhead">The record header length including its string length.</param>
    /// <param name="value">The replacement UTF-8 string.</param>
    /// <returns>The relocated document.</returns>
    private static byte[] ReplaceRecord(byte[] bytes, int offset, int originalLength, int overhead, byte[] value)
    {
        const int twoByteLengthThreshold = 128;
        const int sizeOffset = 1;
        if (value.Length + overhead - 1 >= twoByteLengthThreshold)
        {
            throw new InvalidDataException("The relocated metadata requires a longer record length.");
        }

        var result = new byte[bytes.Length - originalLength + overhead + value.Length];
        bytes.AsSpan(0, offset + overhead).CopyTo(result);
        result[offset + sizeOffset] = (byte)(value.Length + overhead - 1);
        result[offset + overhead - 1] = (byte)value.Length;
        value.CopyTo(result, offset + overhead);
        bytes.AsSpan(offset + originalLength).CopyTo(result.AsSpan(offset + overhead + value.Length));
        return result;
    }

    /// <summary>Finds one unique authenticated SDK record marker.</summary>
    /// <param name="bytes">The document bytes.</param>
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

    /// <summary>Loads a compiled dictionary through a supplied deferred writer factory.</summary>
    /// <param name="dictionary">The destination dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts deferred writers and records their raw value nodes.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets raw value nodes written by the deferred resource writer.</summary>
        internal List<object> Values { get; } = [];

        /// <summary>Gets the number of deferred writer requests.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            return new RecordingWriter(settings, Values);
        }
    }

    /// <summary>Records original value nodes while forwarding them to the normal object writer.</summary>
    /// <param name="settings">The captured parent writer settings.</param>
    /// <param name="values">The raw value observations.</param>
    private sealed class RecordingWriter(XamlObjectWriterSettings settings, List<object> values) :
        XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings)
    {
        /// <inheritdoc/>
        public override void WriteValue(object value)
        {
            values.Add(value);
            base.WriteValue(value);
        }
    }
}
