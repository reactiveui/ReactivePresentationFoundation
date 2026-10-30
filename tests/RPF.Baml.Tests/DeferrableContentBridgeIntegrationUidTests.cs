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

/// <summary>Checks deferred x:Uid directive translation and ordinary writer semantics.</summary>
/// <remarks>The authenticated SDK bytes receive documented synthetic fixture identity and directive-ID mutations.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationUidTests
{
    /// <summary>The unchanged SDK output with an x:Uid directive.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZSAKAAAGdGFyZ2V0HwwAAAAAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADY5AAAAJTcAAAAmCQAAAAAAAAAAAwAAADUDAAAAAwAAABkPC0RlZmVycmVkVWlk/v8kCQAAA3VpZJn9NlwAAAAEBDUEAAAAAwAAAAI=";

    /// <summary>The SDK output's SHA-256.</summary>
    private const string FixtureHash = "176a9875d00ebc47627444360c953ef620adc846891a5e90c7b47a68385af401";

    /// <summary>The SDK UID text.</summary>
    private const string UidText = "DeferredUid";

    /// <summary>The SDK's ordinary label text.</summary>
    private const string LabelText = "uid";

    /// <summary>The known serialized UID directive identifier.</summary>
    private const int UidDirectiveId = -2;

    /// <summary>The SDK's deferred resource key.</summary>
    private const string ResourceKey = "target";

    /// <summary>The initial UID sentinel.</summary>
    private const string InitialUid = "initial";

    /// <summary>The recorded UID directive node.</summary>
    private const string UidNode = "StartMember:x:Uid";

    /// <summary>Replays the UID directive through its alias and an explicitly supplied writer handler.</summary>
    /// <param name="handled">Whether the writer handler consumes the alias assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UidDirectiveUsesLazyWriterAliasAndHandlerAsync(bool handled)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory(handled);
            await using (var stream = new MemoryStream(GetFixture(UidDirectiveId, typeof(DeferrableContentBridgeIntegrationUidProbe)), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(factory.UidHookCalls).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationUidProbe)dictionary[ResourceKey]!;
            await Assert.That(ReferenceEquals(dictionary[ResourceKey], value)).IsTrue();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(factory.ParentHandlerWasCleared).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
            await Assert.That(factory.UidHookCalls).IsEqualTo(1);
            await Assert.That(ReferenceEquals(factory.HookTarget, value)).IsTrue();
            await Assert.That(factory.HookMember!.Name).IsEqualTo(nameof(DeferrableContentBridgeIntegrationUidProbe.Uid));
            await Assert.That(factory.HookMember.IsDirective).IsFalse();
            await Assert.That(factory.HookValue).IsEqualTo(UidText);
            await Assert.That(factory.UidSetterCallsAtHook).IsEqualTo(0);
            await Assert.That(value.UidSetterCalls).IsEqualTo(handled ? 0 : 1);
            await Assert.That(value.Uid).IsEqualTo(handled ? InitialUid : UidText);
            await Assert.That(value.UidAtLabel).IsEqualTo(handled ? InitialUid : UidText);
            await Assert.That(value.Label).IsEqualTo(LabelText);
            await Assert.That(value.LabelSetterCalls).IsEqualTo(1);
            await CheckUidNodes(factory.Writer!, nameof(DeferrableContentBridgeIntegrationUidProbe));
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Preserves a UID directive when the target type declares no alias.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UidDirectiveWithoutAliasDoesNotAssignOrdinaryUidPropertyAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory(false);
            await using (var stream = new MemoryStream(GetFixture(UidDirectiveId, typeof(DeferrableContentBridgeIntegrationUidNoAliasProbe)), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationUidNoAliasProbe)dictionary[ResourceKey]!;
            await Assert.That(value.Uid).IsEqualTo(InitialUid);
            await Assert.That(value.Label).IsEqualTo(LabelText);
            await Assert.That(factory.UidHookCalls).IsEqualTo(0);
            await CheckUidNodes(factory.Writer!, nameof(DeferrableContentBridgeIntegrationUidNoAliasProbe));
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Reports SDK source coordinates on the translated UID directive node.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UidNodeReaderReportsSdkLineInformationAsync()
    {
        var bytes = GetFixture(UidDirectiveId, typeof(DeferrableContentBridgeIntegrationUidProbe));
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        await using var documentStream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        var section = UniqueOffset(bytes, Convert.FromHexString("253700000026090000000000000000"));
        const int firstValueOffset = 15;
        const int keyRecordLength = 10;
        const int sectionLengthOffset = 1;
        const int uidLine = 3;
        const int uidPosition = 3;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + sectionLengthOffset)) - keyRecordLength;
        await using var fragment = new MemoryStream(bytes, section + firstValueOffset, length, false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        using var reader = nodes.GetReader();
        var lineInfo = (IXamlLineInfo)reader;
        await Assert.That(lineInfo.HasLineInfo).IsTrue();
        var found = false;
        while (reader.Read())
        {
            if (reader.NodeType != XamlNodeType.StartMember || !reader.Member.Equals(XamlLanguage.Uid))
            {
                continue;
            }

            found = true;
            await Assert.That(lineInfo.LineNumber).IsEqualTo(uidLine);
            await Assert.That(lineInfo.LinePosition).IsEqualTo(uidPosition);
            break;
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Leaves synthetic Name and unknown directive IDs outside the supported replay cohort.</summary>
    /// <param name="directiveId">The synthetic serialized directive ID.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(32_767)]
    public async Task UnsupportedDefAttributeIdsFallBackBeforeConstructionAsync(int directiveId)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var factory = new RecordingFactory(false);
            await using var stream = new MemoryStream(GetFixture(directiveId, typeof(DeferrableContentBridgeIntegrationUidProbe)), false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(factory.UidHookCalls).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Checks the raw translated node sequence at the UID directive.</summary>
    /// <param name="writer">The deferred object writer.</param>
    /// <param name="typeName">The relocated resource type name.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckUidNodes(TracingWriter writer, string typeName)
    {
        string[] expected =
        [
            $"StartObject:{typeName}",
            UidNode,
            $"Value:{UidText}",
            nameof(XamlNodeType.EndMember),
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationUidProbe.Label)}",
            $"Value:{LabelText}",
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
        ];
        await Assert.That(writer.Nodes.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(writer.Nodes[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Authenticates SDK bytes and applies the bounded type identity and directive-ID relocations.</summary>
    /// <param name="directiveId">The serialized UID or synthetic directive ID.</param>
    /// <param name="ownerType">The observing fixture type.</param>
    /// <returns>The independent compiled document.</returns>
    private static byte[] GetFixture(int directiveId, Type ownerType)
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK UID fixture changed.");
        }

        var assembly = UniqueOffset(bytes, Convert.FromHexString("1C4200003E466978747572652C"));
        var identity = Encoding.UTF8.GetBytes(typeof(DictionaryRoot).Assembly.FullName!);
        const int originalAssemblyLength = 67;
        const int assemblyOverhead = 5;
        var relocated = ReplaceRecord(bytes, assembly, originalAssemblyLength, assemblyOverhead, identity);
        var type = UniqueOffset(relocated, Convert.FromHexString("1D45000000003F4465666572726564466978747572652E"));
        var name = Encoding.UTF8.GetBytes(ownerType.FullName!);
        const int originalTypeLength = 70;
        const int typeOverhead = 7;
        relocated = ReplaceRecord(relocated, type, originalTypeLength, typeOverhead, name);
        var directive = UniqueOffset(relocated, Convert.FromHexString("190F0B4465666572726564556964FEFF"));
        const int textOffset = 3;
        var idOffset = directive + textOffset + Encoding.UTF8.GetByteCount(UidText);
        BinaryPrimitives.WriteInt16LittleEndian(relocated.AsSpan(idOffset), checked((short)directiveId));
        return relocated;
    }

    /// <summary>Rewrites one single-byte-length metadata record while retaining its ID fields.</summary>
    /// <param name="bytes">The input document.</param>
    /// <param name="offset">The record offset.</param>
    /// <param name="originalLength">The original record length.</param>
    /// <param name="overhead">The record header length.</param>
    /// <param name="value">The replacement UTF-8 text.</param>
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

    /// <summary>Finds one unique authenticated SDK marker.</summary>
    /// <param name="bytes">The input bytes.</param>
    /// <param name="marker">The marker to find.</param>
    /// <returns>The marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary through the supplied writer factory.</summary>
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

    /// <summary>Captures parent writer settings and observes UID alias assignments.</summary>
    /// <param name="handled">Whether to consume UID alias assignments.</param>
    private sealed class RecordingFactory(bool handled) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets the UID alias callback count.</summary>
        internal int UidHookCalls { get; private set; }

        /// <summary>Gets the count of UID setters when the callback ran.</summary>
        internal int UidSetterCallsAtHook { get; private set; }

        /// <summary>Gets the callback target.</summary>
        internal object? HookTarget { get; private set; }

        /// <summary>Gets the alias member passed to the callback.</summary>
        internal XamlMember? HookMember { get; private set; }

        /// <summary>Gets the alias value passed to the callback.</summary>
        internal object? HookValue { get; private set; }

        /// <summary>Gets whether the captured parent handler was cleared before writer creation.</summary>
        internal bool ParentHandlerWasCleared { get; private set; }

        /// <summary>Gets the deferred writer that recorded raw nodes.</summary>
        internal TracingWriter? Writer { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new() { XamlSetValueHandler = OnSetValue };

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            ParentHandlerWasCleared = settings.XamlSetValueHandler is null;
            settings.XamlSetValueHandler = OnSetValue;
            Writer = new(settings);
            return Writer;
        }

        /// <summary>Records and optionally consumes the alias assignment.</summary>
        /// <param name="sender">The target instance.</param>
        /// <param name="args">The proposed value.</param>
        private void OnSetValue(object? sender, XamlSetValueEventArgs args)
        {
            if (sender is not DeferrableContentBridgeIntegrationUidProbe target ||
                args.Member.Name != nameof(DeferrableContentBridgeIntegrationUidProbe.Uid))
            {
                return;
            }

            UidHookCalls++;
            UidSetterCallsAtHook = target.UidSetterCalls;
            HookTarget = sender;
            HookMember = args.Member;
            HookValue = args.Value;
            args.Handled = handled;
        }
    }

    /// <summary>Records raw nodes while forwarding to the object writer.</summary>
    /// <param name="settings">The captured parent settings.</param>
    private sealed class TracingWriter(XamlObjectWriterSettings settings) :
        XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings)
    {
        /// <summary>Gets the translated node descriptions.</summary>
        internal List<string> Nodes { get; } = [];

        /// <inheritdoc/>
        public override void WriteStartObject(XamlType xamlType)
        {
            Nodes.Add($"StartObject:{xamlType.Name}");
            base.WriteStartObject(xamlType);
        }

        /// <inheritdoc/>
        public override void WriteStartMember(XamlMember property)
        {
            if (property.Equals(XamlLanguage.Uid))
            {
                Nodes.Add(UidNode);
            }
            else
            {
                Nodes.Add($"StartMember:{property.Name}");
            }

            base.WriteStartMember(property);
        }

        /// <inheritdoc/>
        public override void WriteValue(object value)
        {
            Nodes.Add($"Value:{value}");
            base.WriteValue(value);
        }

        /// <inheritdoc/>
        public override void WriteEndMember()
        {
            Nodes.Add(nameof(XamlNodeType.EndMember));
            base.WriteEndMember();
        }

        /// <inheritdoc/>
        public override void WriteEndObject()
        {
            Nodes.Add(nameof(XamlNodeType.EndObject));
            base.WriteEndObject();
        }
    }
}
