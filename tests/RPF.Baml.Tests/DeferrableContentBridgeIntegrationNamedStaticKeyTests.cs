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

/// <summary>Checks the named StaticExtension.Member form of a compiled resource key.</summary>
/// <remarks>The SDK fixture is unmodified; malformed record controls are explicit protocol mutations.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationNamedStaticKeyTests
{
    /// <summary>The original SDK-compiled dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZR8MAAAAAAAFTGFiZWwfDQEApv0ABk1lbWJlcgP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADY5AAAAJXsAAAAopv0AAAAAAAAANQMAAAA5AAAAJEQBAD5sb2NhbDpEZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VLZXlzLkltcG9ydGFudJn9KQMAAAA2AwAAACQSAAAMbmFtZWQtc3RhdGljmf02kgAAAAQENQQAAAADAAAAAg==";

    /// <summary>The SHA-256 of the original SDK output.</summary>
    private const string FixtureHash = "e9e29666a6bc9aa14b03909af7a9acb6de7b5c88d2bbbb0472e51e75b0149d5d";

    /// <summary>The static member text emitted by the SDK compiler.</summary>
    private const string MemberText = "local:DeferrableContentBridgeIntegrationResourceKeys.Important";

    /// <summary>The synthetic second member text of equal encoded length.</summary>
    private const string AlternateMemberText = "local:DeferrableContentBridgeIntegrationResourceKeys.Alternate";

    /// <summary>The key node starting the static extension.</summary>
    private const string StartStaticNode = "StartObject:StaticExtension";

    /// <summary>The key node starting the Member property.</summary>
    private const string StartMemberNode = "StartMember:Member";

    /// <summary>The key node ending a member.</summary>
    private const string EndMemberNode = "EndMember";

    /// <summary>The key node ending an object.</summary>
    private const string EndObjectNode = "EndObject";

    /// <summary>The number of nodes observed before duplicate member rejection.</summary>
    private const int RepeatedFailureNodeCount = 5;

    /// <summary>The value's SDK-compiled label.</summary>
    private const string Label = "named-static";

    /// <summary>The unique fixed prefix of the named member record.</summary>
    private const string MemberRecordPrefix = "244401003E";

    /// <summary>The number of bytes before the member text in the record.</summary>
    private const int MemberRecordPrefixSize = 5;

    /// <summary>The offset of the member identifier inside its record.</summary>
    private const int MemberRecordAttributeOffset = 2;

    /// <summary>Installs the named key before lazily constructing its resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInFactoryEvaluatesNamedKeyBeforeLazyValueAsync()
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

            await Assert.That(state.Calls.Count).IsEqualTo(1);
            await Assert.That(state.Calls[0]).IsEqualTo("A");
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyA]!;
            await Assert.That(value.Label).IsEqualTo(Label);
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
            await Assert.That(state.ValueSetters).IsEqualTo(1);
            await Assert.That(ReferenceEquals(dictionary[state.KeyA], value)).IsTrue();
            await Assert.That(state.Calls.Count).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Passes the named member nodes through the supplied writer before resolving the key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedFactoryReceivesNamedMemberNodeStreamAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory { CountGetterCalls = () => state.Calls.Count };
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            string[] expected =
            [
                StartStaticNode,
                StartMemberNode,
                $"Value:{MemberText}",
                EndMemberNode,
                EndObjectNode
            ];
            await Assert.That(factory.Nodes.Count).IsEqualTo(expected.Length);
            for (var index = 0; index < expected.Length; index++)
            {
                await Assert.That(factory.Nodes[index]).IsEqualTo(expected[index]);
            }

            await Assert.That(factory.GetterCallsAtKeyEnd).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(1);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyA]!;
            await Assert.That(value.Label).IsEqualTo(Label);
            await Assert.That(factory.ValueWriters).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Lets the supplied key writer decide how repeated named members are handled.</summary>
    /// <param name="skipDuplicates">Whether the supplied key writer accepts duplicate members.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SyntheticRepeatedMemberUsesKeyWriterDuplicatePolicyAsync(bool skipDuplicates)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory { SkipDuplicateCheck = skipDuplicates, CountGetterCalls = () => state.Calls.Count };
            await using var stream = new MemoryStream(InsertRepeatedMember(GetSdkFixture()), false);
            if (!skipDuplicates)
            {
                var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
                await Assert.That(error!.InnerException).IsTypeOf<XamlDuplicateMemberException>();
                var duplicate = (XamlDuplicateMemberException)error.InnerException!;
                await Assert.That(duplicate.DuplicateMember.Name).IsEqualTo(nameof(StaticExtension.Member));
                await Assert.That(duplicate.ParentType.UnderlyingType).IsEqualTo(typeof(StaticExtension));
                await Assert.That(factory.Nodes.Count).IsEqualTo(RepeatedFailureNodeCount);
                await Assert.That(factory.Nodes[^1]).IsEqualTo(StartMemberNode);
                await Assert.That(dictionary.Count).IsEqualTo(0);
                await Assert.That(state.Calls.Count).IsEqualTo(0);
                await Assert.That(state.ValueConstructions).IsEqualTo(0);
                return;
            }

            Load(dictionary, stream, factory);
            string[] expected =
            [
                StartStaticNode,
                StartMemberNode,
                $"Value:{MemberText}",
                EndMemberNode,
                StartMemberNode,
                $"Value:{AlternateMemberText}",
                EndMemberNode,
                EndObjectNode
            ];
            await Assert.That(factory.Nodes.Count).IsEqualTo(expected.Length);
            for (var index = 0; index < expected.Length; index++)
            {
                await Assert.That(factory.Nodes[index]).IsEqualTo(expected[index]);
            }

            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.GetterCallsAtKeyEnd).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(1);
            await Assert.That(state.Calls[0]).IsEqualTo("B");
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsFalse();
            await Assert.That(dictionary.ContainsKey(state.KeyB)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyB]!;
            await Assert.That(value.Label).IsEqualTo(Label);
            await Assert.That(factory.ValueWriters).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Applies the built-in key writer's default duplicate-member policy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInKeyWriterRejectsSyntheticRepeatedMemberAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            await using var stream = new MemoryStream(InsertRepeatedMember(GetSdkFixture()), false);
            var error = await Assert.That(() => Load(dictionary, stream, null)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<XamlDuplicateMemberException>();
            var duplicate = (XamlDuplicateMemberException)error.InnerException!;
            await Assert.That(duplicate.DuplicateMember.Name).IsEqualTo(nameof(StaticExtension.Member));
            await Assert.That(duplicate.ParentType.UnderlyingType).IsEqualTo(typeof(StaticExtension));
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects a repeated-member section before key evaluation when dictionary state forbids it.</summary>
    /// <param name="activeReader">Whether an earlier deferred section is active instead of Source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedMemberHonorsDictionaryGuardsAsync(bool activeReader)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            if (activeReader)
            {
                await using var initial = new MemoryStream(GetSdkFixture(), false);
                Load(dictionary, initial, new RecordingFactory());
                state.Calls.Clear();
            }
            else
            {
                var source = new Uri("https://example.test/repeated-named-static-source.xaml");
                ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
                dictionary.Source = source;
            }

            var factory = new RecordingFactory { SkipDuplicateCheck = true };
            await using var stream = new MemoryStream(InsertRepeatedMember(GetSdkFixture()), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(factory.Nodes.Count).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects a Source assignment before requesting a named key writer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceRejectionPrecedesNamedKeyEvaluationAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var source = new Uri("https://example.test/named-static-source.xaml");
            ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
            var dictionary = new DictionaryRoot { Source = source };
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects a synthetic wrong owner or converter before evaluating any key.</summary>
    /// <param name="wrongConverter">Whether to alter the converter instead of the member identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsupportedNamedMemberIsNotEvaluatedAsync(bool wrongConverter)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var bytes = GetSdkFixture();
            var marker = Convert.FromHexString(MemberRecordPrefix);
            var offset = bytes.AsSpan().IndexOf(marker);
            if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
            {
                throw new InvalidDataException("The authenticated named member record changed.");
            }

            if (wrongConverter)
            {
                var converter = offset + MemberRecordPrefixSize + Encoding.UTF8.GetByteCount(MemberText);
                bytes[converter] = 0;
                bytes[converter + 1] = 0;
            }
            else
            {
                bytes[offset + MemberRecordAttributeOffset] = 0;
            }

            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(bytes, false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Duplicates the SDK member record, changing only the copied static member text.</summary>
    /// <param name="bytes">The authenticated SDK document.</param>
    /// <returns>The explicitly synthetic duplicate-member document.</returns>
    private static byte[] InsertRepeatedMember(byte[] bytes)
    {
        var section = UniqueOffset(bytes, Convert.FromHexString("257B00000028A6FD00000000000000"));
        var member = UniqueOffset(bytes, Convert.FromHexString(MemberRecordPrefix));
        const int converterSize = 2;
        const int sectionLengthOffset = 1;
        var recordLength = MemberRecordPrefixSize + Encoding.UTF8.GetByteCount(MemberText) + converterSize;
        var record = bytes.AsSpan(member, recordLength).ToArray();
        var suffix = record.AsSpan().IndexOf("Important"u8);
        if (suffix < 0 || record.AsSpan(suffix + 1).IndexOf("Important"u8) >= 0)
        {
            throw new InvalidDataException("The authenticated static member marker changed.");
        }

        "Alternate"u8.CopyTo(record.AsSpan(suffix));
        var insertion = member + recordLength;
        var result = new byte[bytes.Length + recordLength];
        bytes.AsSpan(0, insertion).CopyTo(result);
        record.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + recordLength));
        var length = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + sectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + sectionLengthOffset), length + recordLength);
        return result;
    }

    /// <summary>Finds one unique authenticated SDK record marker.</summary>
    /// <param name="bytes">The document bytes.</param>
    /// <param name="marker">The marker to find.</param>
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

    /// <summary>Decodes and authenticates the original SDK output.</summary>
    /// <returns>The independent fixture bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != FixtureHash)
        {
            throw new InvalidDataException("The SDK named static key fixture changed.");
        }

        return bytes;
    }

    /// <summary>Loads a compiled dictionary through an optional supplied writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The supplied writer factory, if any.</param>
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

    /// <summary>Separates key writers from lazy resource writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets whether the key writer skips duplicate member checks.</summary>
        internal bool SkipDuplicateCheck { get; init; }

        /// <summary>Gets the getter-call counter sampled when the key object ends.</summary>
        internal Func<int>? CountGetterCalls { get; init; }

        /// <summary>Gets the sampled getter count at the end of the key node stream.</summary>
        internal int GetterCallsAtKeyEnd { get; private set; } = -1;

        /// <summary>Gets the captured key node descriptions.</summary>
        internal List<string> Nodes { get; } = [];

        /// <summary>Gets the null-settings key writer count.</summary>
        internal int KeyWriters { get; private set; }

        /// <summary>Gets the value writer count.</summary>
        internal int ValueWriters { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            if (settings is null)
            {
                KeyWriters++;
                return new RecordingWriter(
                    Nodes,
                    () => GetterCallsAtKeyEnd = CountGetterCalls?.Invoke() ?? -1,
                    SkipDuplicateCheck);
            }

            ValueWriters++;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }

    /// <summary>Records the key stream while leaving its root markup extension unevaluated.</summary>
    /// <param name="nodes">The node descriptions.</param>
    /// <param name="recordEnd">The callback after the key object ends.</param>
    /// <param name="skipDuplicates">Whether to skip duplicate member checks.</param>
    private sealed class RecordingWriter(List<string> nodes, Action recordEnd, bool skipDuplicates) : XamlObjectWriter(
        System.Windows.Markup.XamlReader.GetWpfSchemaContext(),
        new XamlObjectWriterSettings { SkipProvideValueOnRoot = true, SkipDuplicatePropertyCheck = skipDuplicates })
    {
        /// <inheritdoc/>
        public override void WriteStartObject(XamlType xamlType)
        {
            nodes.Add($"StartObject:{xamlType.Name}");
            base.WriteStartObject(xamlType);
        }

        /// <inheritdoc/>
        public override void WriteStartMember(XamlMember property)
        {
            nodes.Add($"StartMember:{property.Name}");
            base.WriteStartMember(property);
        }

        /// <inheritdoc/>
        public override void WriteValue(object value)
        {
            nodes.Add($"Value:{value}");
            base.WriteValue(value);
        }

        /// <inheritdoc/>
        public override void WriteEndMember()
        {
            nodes.Add(EndMemberNode);
            base.WriteEndMember();
        }

        /// <inheritdoc/>
        public override void WriteEndObject()
        {
            nodes.Add(EndObjectNode);
            base.WriteEndObject();
            recordEnd();
        }
    }
}
