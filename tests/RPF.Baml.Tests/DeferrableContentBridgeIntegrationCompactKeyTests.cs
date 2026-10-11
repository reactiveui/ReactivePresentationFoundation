// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks compact positional component keys in deferred SDK-compiled dictionaries.</summary>
/// <remarks>The authenticated SDK bytes receive a bounded local assembly identity relocation before loading.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationCompactKeyTests
{
    /// <summary>The unchanged SDK output containing one compact component key.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZR8MAAAAAAAFTGFiZWwD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACV6AAAAKKH/AAAAAAAAADUDAAAAOQAAACoDTf0AKhA3NWxvY2FsOkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25SZXNvdXJjZVByb2JlKwQQBwVUb2tlbispAwAAADYDAAAAJA0AAAdjb21wYWN0mf02ngAAAAQENQQAAAADAAAAAg==";

    /// <summary>The SHA-256 of the SDK output.</summary>
    private const string FixtureHash = "547d9ca4956604cff9c2c229261b83e45770bd82e93a3298f84f71f31ca621f6";

    /// <summary>The component resource identifier.</summary>
    private const string ResourceId = "Token";

    /// <summary>The SDK value label.</summary>
    private const string ValueLabel = "compact";

    /// <summary>The expected count of independently constructed nonshared values.</summary>
    private const int UnsharedValueCount = 2;

    /// <summary>The positional member trace entry.</summary>
    private const string PositionalMemberTrace = "member:positional";

    /// <summary>The end-member trace entry.</summary>
    private const string EndMemberTrace = "end-member";

    /// <summary>The end-object trace entry.</summary>
    private const string EndObjectTrace = "end-object";

    /// <summary>The value trace prefix.</summary>
    private const string ValueTrace = "value:";

    /// <summary>The SDK's qualified type name inside the nested TypeExtension.</summary>
    private const string QualifiedType = "local:DeferrableContentBridgeIntegrationResourceProbe";

    /// <summary>Loads the compact key with the built-in factory and inflates its value lazily.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInFactoryResolvesNestedTypeAndCachesValueAsync()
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
            await Assert.That(dictionary.ContainsKey(key)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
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

    /// <summary>Replays the nested positional key nodes before lazy shared or unshared values.</summary>
    /// <param name="skipRoot">Whether the key writer returns the root markup extension.</param>
    /// <param name="unshared">Whether synthetic shared flags request independent values.</param>
    /// <param name="headerFlags">Whether synthetic nonzero key header flags are supplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(true, false, true)]
    public async Task SuppliedFactorySeesNestedNodesAndLazyValuesAsync(bool skipRoot, bool unshared, bool headerFlags)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var bytes = MutateKeyHeader(GetSdkFixture(), unshared, headerFlags);
            var factory = new RecordingFactory(skipRoot);
            var dictionary = new DictionaryRoot();
            await using (var stream = new MemoryStream(bytes, false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await AssertTrace(factory.KeyWriter!);
            var key = new ComponentResourceKey(typeof(DeferrableContentBridgeIntegrationResourceProbe), ResourceId);
            await Assert.That(dictionary.ContainsKey(key)).IsTrue();
            var first = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[key]!;
            var second = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[key]!;
            await Assert.That(first.Label).IsEqualTo(ValueLabel);
            await Assert.That(second.Label).IsEqualTo(ValueLabel);
            await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!unshared);
            var expected = unshared ? UnsharedValueCount : 1;
            await Assert.That(factory.ValueWriters).IsEqualTo(expected);
            await Assert.That(state.ValueConstructions).IsEqualTo(expected);
            await Assert.That(state.ValueSetters).IsEqualTo(expected);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Applies a synthetic nested-header line record before the nested StartObject.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTypeStartUsesLookedAheadLineInformationAsync()
    {
        const int expectedLine = 70;
        const int expectedPosition = 5;
        var factory = new RecordingFactory(true);
        var dictionary = new DictionaryRoot();
        await using var stream = new MemoryStream(InsertNestedLine(GetSdkFixture(), expectedLine, expectedPosition), false);
        Load(dictionary, stream, factory);
        await AssertTrace(factory.KeyWriter!);
        await Assert.That(factory.KeyWriter!.NestedLine).IsEqualTo(expectedLine);
        await Assert.That(factory.KeyWriter.NestedPosition).IsEqualTo(expectedPosition);
    }

    /// <summary>Rejects synthetic unsupported flags on the nested TypeExtension element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTypeFlagsRemainUnsupportedBeforeKeyWriterAsync()
    {
        var bytes = GetSdkFixture();
        var offset = UniqueOffset(bytes, Convert.FromHexString("034DFD002A103735"));
        const int nestedFlagsOffset = 3;
        bytes[offset + nestedFlagsOffset] = 1;
        var factory = new RecordingFactory(true);
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.KeyWriters).IsEqualTo(0);
        await Assert.That(factory.ValueWriters).IsEqualTo(0);
    }

    /// <summary>Checks exact positional nesting, types, and original text in writer order.</summary>
    /// <param name="writer">The key writer that observed the node stream.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTrace(TracingWriter writer)
    {
        string[] expected =
        [
            "object:ComponentResourceKey",
            PositionalMemberTrace,
            "object:TypeExtension",
            PositionalMemberTrace,
            ValueTrace + QualifiedType,
            EndMemberTrace,
            EndObjectTrace,
            ValueTrace + ResourceId,
            EndMemberTrace,
            EndObjectTrace,
        ];
        await Assert.That(writer.Trace.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(writer.Trace[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Decodes the SDK bytes and relocates their local assembly identity.</summary>
    /// <returns>The authenticated and relocated document.</returns>
    private static byte[] GetSdkFixture()
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return RelocateLocalAssembly(bytes);
    }

    /// <summary>Relocates the bounded local assembly metadata to the actual test component.</summary>
    /// <param name="bytes">The authenticated compiler output.</param>
    /// <returns>The relocated document.</returns>
    private static byte[] RelocateLocalAssembly(byte[] bytes)
    {
        var offset = UniqueOffset(bytes, Convert.FromHexString("1C4200003E466978747572652C"));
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

    /// <summary>Changes only the synthetic key-header flags and sharing fields when requested.</summary>
    /// <param name="bytes">The relocated SDK document.</param>
    /// <param name="unshared">Whether to set Shared=false and SharedSet=true.</param>
    /// <param name="headerFlags">Whether to set a nonzero key-header flag.</param>
    /// <returns>The mutated document.</returns>
    private static byte[] MutateKeyHeader(byte[] bytes, bool unshared, bool headerFlags)
    {
        var offset = UniqueOffset(bytes, Convert.FromHexString("28A1FF00000000000000350300000039000000"));
        const int flagsOffset = 3;
        const int sharedSetOffset = 9;
        if (headerFlags)
        {
            bytes[offset + flagsOffset] = 1;
        }

        if (unshared)
        {
            bytes[offset + sharedSetOffset] = 1;
        }

        return bytes;
    }

    /// <summary>Inserts an SDK-shaped line record after the nested type header.</summary>
    /// <param name="bytes">The relocated SDK document.</param>
    /// <param name="line">The synthetic line number.</param>
    /// <param name="position">The synthetic line position.</param>
    /// <returns>The document with updated bounded length.</returns>
    private static byte[] InsertNestedLine(byte[] bytes, int line, int position)
    {
        var section = UniqueOffset(bytes, Convert.FromHexString("257A00000028A1FF00000000000000"));
        var nested = UniqueOffset(bytes, Convert.FromHexString("034DFD002A103735"));
        const int nestedHeaderLength = 4;
        const int lineRecordLength = 9;
        const int sectionLengthOffset = 1;
        const int lineOffset = 1;
        const int positionOffset = 5;
        const byte lineRecord = 0x35;
        var insert = nested + nestedHeaderLength;
        var result = new byte[bytes.Length + lineRecordLength];
        bytes.AsSpan(0, insert).CopyTo(result);
        result[insert] = lineRecord;
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(insert + lineOffset), line);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(insert + positionOffset), position);
        bytes.AsSpan(insert).CopyTo(result.AsSpan(insert + lineRecordLength));
        var length = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + sectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + sectionLengthOffset), length + lineRecordLength);
        return result;
    }

    /// <summary>Finds one unique SDK record marker.</summary>
    /// <param name="bytes">The bytes to inspect.</param>
    /// <param name="marker">The marker to locate.</param>
    /// <returns>The marker position.</returns>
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
    /// <param name="factory">The optional writer factory.</param>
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

    /// <summary>Creates a tracing key writer and counts deferred value writers.</summary>
    /// <param name="skipRoot">Whether the key writer returns its root markup extension.</param>
    private sealed class RecordingFactory(bool skipRoot) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the tracing writer used for the compiled key.</summary>
        internal TracingWriter? KeyWriter { get; private set; }

        /// <summary>Gets the count of null-settings key writers.</summary>
        internal int KeyWriters { get; private set; }

        /// <summary>Gets the count of value writers.</summary>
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
            KeyWriter = new(skipRoot);
            var assembly = typeof(DeferrableContentBridgeIntegrationResourceProbe).Assembly.FullName;
            KeyWriter.WriteNamespace(new($"clr-namespace:DeferredFixture;assembly={assembly}", "local"));
            return KeyWriter;
        }
    }

    /// <summary>Records the actual key node sequence while preserving normal writer behavior.</summary>
    /// <param name="skipRoot">Whether to leave the root markup extension unresolved.</param>
    private sealed class TracingWriter(bool skipRoot) :
        XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), new XamlObjectWriterSettings { SkipProvideValueOnRoot = skipRoot }),
        IXamlLineInfoConsumer
    {
        /// <summary>The current source line.</summary>
        private int _line;

        /// <summary>The current source position.</summary>
        private int _position;

        /// <summary>Gets the recorded key node sequence.</summary>
        internal List<string> Trace { get; } = [];

        /// <summary>Gets the line at the nested TypeExtension start.</summary>
        internal int NestedLine { get; private set; }

        /// <summary>Gets the position at the nested TypeExtension start.</summary>
        internal int NestedPosition { get; private set; }

        /// <inheritdoc/>
        bool IXamlLineInfoConsumer.ShouldProvideLineInfo => true;

        /// <inheritdoc/>
        public override void WriteStartObject(XamlType xamlType)
        {
            Trace.Add($"object:{xamlType.UnderlyingType!.Name}");
            if (xamlType.UnderlyingType == typeof(TypeExtension))
            {
                NestedLine = _line;
                NestedPosition = _position;
            }

            base.WriteStartObject(xamlType);
        }

        /// <inheritdoc/>
        public override void WriteStartMember(XamlMember property)
        {
            Trace.Add(property.Equals(XamlLanguage.PositionalParameters) ? PositionalMemberTrace : $"member:{property.Name}");
            base.WriteStartMember(property);
        }

        /// <inheritdoc/>
        public override void WriteValue(object value)
        {
            Trace.Add(ValueTrace + value);
            base.WriteValue(value);
        }

        /// <inheritdoc/>
        public override void WriteEndMember()
        {
            Trace.Add(EndMemberTrace);
            base.WriteEndMember();
        }

        /// <inheritdoc/>
        public override void WriteEndObject()
        {
            Trace.Add(EndObjectTrace);
            base.WriteEndObject();
        }

        /// <inheritdoc/>
        void IXamlLineInfoConsumer.SetLineInfo(int lineNumber, int linePosition)
        {
            _line = lineNumber;
            _position = linePosition;
            SetLineInfo(lineNumber, linePosition);
        }
    }
}
