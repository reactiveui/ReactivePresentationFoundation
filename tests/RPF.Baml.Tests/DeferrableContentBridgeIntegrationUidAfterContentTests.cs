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

/// <summary>Checks synthetic UID records following implicit collection or content members.</summary>
/// <remarks>The compiler output is authenticated before a UID and line record are inserted.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationUidAfterContentTests
{
    /// <summary>The authenticated populated-resource fixture field.</summary>
    private const string PopulatedFixtureName = "PopulatedFixture";

    /// <summary>The authenticated content-resource fixture field.</summary>
    private const string ContentFixtureName = "ContentFixture";

    /// <summary>The SDK populated-resource hash.</summary>
    private const string PopulatedHash = "ecc62ea2acc3be85d17637ba94476783f64929f42ea210ff6e3c577af5d22a13";

    /// <summary>The SDK content-resource hash.</summary>
    private const string ContentHash = "06786b5b3d4e68e8dfcaa7946a1b75aa75fafa713f28b5edfc869a4c21647236";

    /// <summary>The synthetic UID value.</summary>
    private const string UidText = "AfterItems";

    /// <summary>The shared populated resource key.</summary>
    private const string PopulatedKey = "shared";

    /// <summary>The content resource key.</summary>
    private const string ContentKey = "content";

    /// <summary>The UID record's synthetic line.</summary>
    private const int UidLine = 70;

    /// <summary>The UID record's synthetic position.</summary>
    private const int UidPosition = 5;

    /// <summary>The serialized UID directive identifier.</summary>
    private const int UidId = -2;

    /// <summary>Applies the synthetic UID only after the implicit member and its child are complete.</summary>
    /// <param name="content">Whether the implicit member is Selected rather than Items.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UidAfterImplicitMemberIsAppliedLazilyAsync(bool content)
    {
        ResetCounts();
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(InsertUid(GetFixture(content), content, UidId), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(factory.UidCalls).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var value = dictionary[content ? ContentKey : PopulatedKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(factory.UidCalls).IsEqualTo(1);
        await Assert.That(factory.UidValue).IsEqualTo(UidText);
        await Assert.That(factory.SetterCallsAtHook).IsEqualTo(0);
        await Assert.That(factory.ChildWasCompleteAtHook).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[content ? ContentKey : PopulatedKey], value)).IsTrue();
        if (content)
        {
            var root = (DeferrableContentBridgeIntegrationContentParent)value;
            var item = root.OriginalChildren[0];
            await Assert.That(ReferenceEquals(factory.UidTarget, item)).IsTrue();
            await Assert.That(item.Uid).IsEqualTo(UidText);
            await Assert.That(item.UidSetterCalls).IsEqualTo(1);
            await Assert.That(item.SelectedSetterCalls).IsEqualTo(1);
            await Assert.That(item.AddCalls).IsEqualTo(0);
        }
        else
        {
            var root = (DeferrableContentBridgeIntegrationPopulatedParent)value;
            var item = root.OriginalChildren[0];
            await Assert.That(ReferenceEquals(factory.UidTarget, item)).IsTrue();
            await Assert.That(item.Uid).IsEqualTo(UidText);
            await Assert.That(item.UidSetterCalls).IsEqualTo(1);
            await Assert.That(item.CountAtUidSetter).IsEqualTo(1);
            await Assert.That(item.AddCalls).IsEqualTo(1);
        }
    }

    /// <summary>Emits EndMember before UID at the UID record's current coordinates.</summary>
    /// <param name="content">Whether the implicit member is Selected rather than Items.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UidAfterImplicitMemberPreservesNodeAndLineOrderAsync(bool content)
    {
        var nodes = ReadNodes(InsertUid(GetFixture(content), content, UidId), content);
        var value = nodes.IndexOf($"Value:{UidText}@{UidLine}:{UidPosition}");
        const int predecessorCount = 2;
        await Assert.That(value >= predecessorCount).IsTrue();
        await Assert.That(nodes[value - predecessorCount]).IsEqualTo($"{nameof(XamlNodeType.EndMember)}@{UidLine}:{UidPosition}");
        await Assert.That(nodes[value - 1]).IsEqualTo($"StartMember:{XamlLanguage.Uid.Name}@{UidLine}:{UidPosition}");
        await Assert.That(nodes[value + 1]).IsEqualTo($"{nameof(XamlNodeType.EndMember)}@{UidLine}:{UidPosition}");
    }

    /// <summary>Leaves Name and unknown directive IDs outside the supported implicit-member cohort.</summary>
    /// <param name="content">Whether the implicit member is Selected rather than Items.</param>
    /// <param name="directiveId">The synthetic unsupported directive ID.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, -1)]
    [Arguments(false, 32_767)]
    [Arguments(true, -1)]
    [Arguments(true, 32_767)]
    public async Task OtherDirectivesFallBackBeforeConstructionAsync(bool content, int directiveId)
    {
        ResetCounts();
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(InsertUid(GetFixture(content), content, directiveId), false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(factory.UidCalls).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
    }

    /// <summary>Clears fixture observations before one independent test.</summary>
    private static void ResetCounts()
    {
        DeferrableContentBridgeIntegrationPopulatedParent.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedItem.Constructions = 0;
        DeferrableContentBridgeIntegrationContentParent.Constructions = 0;
        DeferrableContentBridgeIntegrationContentItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
    }

    /// <summary>Obtains and authenticates the unchanged SDK fixture.</summary>
    /// <param name="content">Whether to use the content-property fixture.</param>
    /// <returns>The independent compiler output bytes.</returns>
    private static byte[] GetFixture(bool content)
    {
        var name = content ? ContentFixtureName : PopulatedFixtureName;
        var field = typeof(DeferrableContentBridgeIntegrationPopulatedItemsTests).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        var hash = content ? ContentHash : PopulatedHash;
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(hash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Inserts a synthetic line and directive after the completed SDK child.</summary>
    /// <param name="bytes">The authenticated compiler output.</param>
    /// <param name="content">Whether this is the content-property fixture.</param>
    /// <param name="directiveId">The UID or synthetic unsupported identifier.</param>
    /// <returns>The synthetic compiled document.</returns>
    private static byte[] InsertUid(byte[] bytes, bool content, int directiveId)
    {
        var section = UniqueOffset(bytes, Convert.FromHexString(content
            ? "256A00000026090000000000000000"
            : "25EC00000026090000000000000000260901006C0000000001"));
        var childMarker = Convert.FromHexString(content
            ? "03020000240E02000873656C656374656499FD363C00000004"
            : "03020000350600000006000000240B020005666972737499FD363C00000004");
        var child = UniqueOffset(bytes, childMarker);
        var record = CreateUidRecord(directiveId);
        var insertion = child + childMarker.Length;
        var result = new byte[bytes.Length + record.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        record.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + record.Length));
        const int sectionLengthOffset = 1;
        var length = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + sectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + sectionLengthOffset), length + record.Length);
        if (!content)
        {
            const int secondKeyOffset = 19;
            var second = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + secondKeyOffset));
            BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + secondKeyOffset), second + record.Length);
        }

        return result;
    }

    /// <summary>Creates one full line record and one bounded DefAttribute record.</summary>
    /// <param name="directiveId">The signed directive ID.</param>
    /// <returns>The encoded synthetic records.</returns>
    private static byte[] CreateUidRecord(int directiveId)
    {
        const int lineRecordLength = 9;
        const int textOffset = 3;
        const byte lineRecord = 0x35;
        const byte defAttribute = 0x19;
        const int lineOffset = 1;
        const int positionOffset = 5;
        const int recordSizeOffset = 1;
        const int textSizeOffset = 2;
        const int idLength = 2;
        var text = "AfterItems"u8;
        var record = new byte[lineRecordLength + textOffset + text.Length + idLength];
        record[0] = lineRecord;
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(lineOffset), UidLine);
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(positionOffset), UidPosition);
        record[lineRecordLength] = defAttribute;
        record[lineRecordLength + recordSizeOffset] = (byte)(text.Length + textOffset + idLength - 1);
        record[lineRecordLength + textSizeOffset] = (byte)text.Length;
        text.CopyTo(record.AsSpan(lineRecordLength + textOffset));
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(lineRecordLength + textOffset + text.Length), checked((short)directiveId));
        return record;
    }

    /// <summary>Reads first-resource nodes and their reader coordinates after translation.</summary>
    /// <param name="bytes">The synthetic SDK-derived document.</param>
    /// <param name="content">Whether the content-property fixture is used.</param>
    /// <returns>The ordered node descriptions.</returns>
    private static List<string> ReadNodes(byte[] bytes, bool content)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var documentStream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        var marker = content
            ? "2609000000000000000003000000350300000003000000"
            : "2609000000000000000026090100";
        const int sectionHeaderLength = 5;
        var section = UniqueOffset(bytes, Convert.FromHexString(marker)) - sectionHeaderLength;
        const int sectionLengthOffset = 1;
        const int secondKeyOffset = 19;
        const int contentValueOffset = 15;
        const int populatedValueOffset = 25;
        const int keyRecordLength = 10;
        var length = content
            ? BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + sectionLengthOffset)) - keyRecordLength
            : BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        using var fragment = new MemoryStream(bytes, section + (content ? contentValueOffset : populatedValueOffset), length, false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        using var reader = nodes.GetReader();
        var line = (IXamlLineInfo)reader;
        List<string> result = [];
        while (reader.Read())
        {
            var name = reader.NodeType switch
            {
                XamlNodeType.StartMember => $"StartMember:{reader.Member.Name}",
                XamlNodeType.Value => $"Value:{reader.Value}",
                _ => reader.NodeType.ToString(),
            };
            result.Add($"{name}@{line.LineNumber}:{line.LinePosition}");
        }

        return result;
    }

    /// <summary>Finds one unique authenticated SDK marker.</summary>
    /// <param name="bytes">The input bytes.</param>
    /// <param name="marker">The marker.</param>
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

    /// <summary>Loads a compiled dictionary through the supplied deferred writer factory.</summary>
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

    /// <summary>Observes the alias callback supplied to each deferred writer.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the deferred writer count.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets the UID callback count.</summary>
        internal int UidCalls { get; private set; }

        /// <summary>Gets the callback target.</summary>
        internal object? UidTarget { get; private set; }

        /// <summary>Gets the UID value supplied to the callback.</summary>
        internal object? UidValue { get; private set; }

        /// <summary>Gets the UID setter count when the callback ran.</summary>
        internal int SetterCallsAtHook { get; private set; }

        /// <summary>Gets whether the implicit child had completed by the callback.</summary>
        internal bool ChildWasCompleteAtHook { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            settings.XamlSetValueHandler = OnSetValue;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }

        /// <summary>Records the UID alias and the previously completed child.</summary>
        /// <param name="sender">The destination object.</param>
        /// <param name="args">The proposed value.</param>
        private void OnSetValue(object? sender, XamlSetValueEventArgs args)
        {
            if (args.Member.Name != nameof(DeferrableContentBridgeIntegrationPopulatedItem.Uid))
            {
                return;
            }

            UidTarget = sender;
            UidValue = args.Value;
            UidCalls++;
            if (sender is DeferrableContentBridgeIntegrationPopulatedItem item)
            {
                SetterCallsAtHook = item.UidSetterCalls;
                ChildWasCompleteAtHook = item.Count == 1 && item.AddCalls == 1;
            }
            else if (sender is DeferrableContentBridgeIntegrationContentItem content)
            {
                SetterCallsAtHook = content.UidSetterCalls;
                ChildWasCompleteAtHook = content.Selected is not null && content.SelectedSetterCalls == 1;
            }
        }
    }
}
