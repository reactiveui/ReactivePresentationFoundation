// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks collection Items framing around a later scalar property.</summary>
/// <remarks>The first fixture is unchanged WPF SDK output; the repeated-Items case is a protocol mutation.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationAfterItemsTests
{
    /// <summary>The SHA-256 of the unchanged SDK output.</summary>
    private const string FixtureHash = "b759284994fdfe459e8ffc4f06380ccf8a19514fa110ec96fc25cde7432129a9";

    /// <summary>The compiled document reader type name.</summary>
    private const string ReaderTypeName = "RPF.Baml.BamlDocumentReader";

    /// <summary>The compiled document population method name.</summary>
    private const string PopulateMethod = "Populate";

    /// <summary>The SDK resource key and following item label.</summary>
    private const string AfterText = "after";

    /// <summary>The first nested node label.</summary>
    private const string FirstLabel = "first";

    /// <summary>The second synthetic node label.</summary>
    private const string OtherLabel = "other";

    /// <summary>The number of nodes in the repeated-Items control.</summary>
    private const int TwoNodes = 2;

    /// <summary>Checks the raw SDK node order across the implicit Items-to-property transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SdkFragmentClosesItemsBeforeLaterPropertyAsync()
    {
        var bytes = GetAfterFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var nodes = ReadTranslatedNodes(bytes);
        var item = nodes.FindIndex(static node => node.Kind == XamlNodeType.StartObject
            && node.Type == typeof(DeferrableContentBridgeIntegrationPopulatedItem));
        await Assert.That(item >= 0).IsTrue();
        var position = item + 1;
        await AssertNode(nodes[position], XamlNodeType.StartMember, XamlLanguage.Items.Name, null);
        position++;
        var nested = nodes[position];
        position++;
        await Assert.That(nested.Kind).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(nested.Type).IsEqualTo(typeof(DeferrableContentBridgeIntegrationPopulatedNode));
        await AssertNode(nodes[position], XamlNodeType.StartMember, nameof(DeferrableContentBridgeIntegrationPopulatedNode.Label), null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.Value, null, FirstLabel);
        position++;
        await AssertNode(nodes[position], XamlNodeType.EndMember, null, null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.EndObject, null, null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.EndMember, null, null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.StartMember, nameof(DeferrableContentBridgeIntegrationPopulatedItem.Label), null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.Value, null, AfterText);
        position++;
        await AssertNode(nodes[position], XamlNodeType.EndMember, null, null);
        position++;
        await AssertNode(nodes[position], XamlNodeType.EndObject, null, null);
    }

    /// <summary>Checks repeated implicit Items against the writer's duplicate-member setting.</summary>
    /// <param name="skipDuplicates">Whether duplicate member checks are disabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SyntheticReopenedItemsHonorsWriterDuplicateSettingAsync(bool skipDuplicates)
    {
        DeferrableContentBridgeIntegrationPopulatedParent.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
        var original = GetAfterFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(original))).IsEqualTo(FixtureHash);
        var bytes = AddNodeAfterProperty(original);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory(skipDuplicates);
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        if (!skipDuplicates)
        {
            var error = await Assert.That(() => _ = dictionary[AfterText]).Throws<System.Windows.Markup.XamlParseException>();
            await Assert.That(error!.InnerException).IsTypeOf<XamlDuplicateMemberException>();
            var duplicate = (XamlDuplicateMemberException)error.InnerException!;
            await Assert.That(ReferenceEquals(duplicate.DuplicateMember, XamlLanguage.Items)).IsTrue();
            await Assert.That(duplicate.ParentType.UnderlyingType).IsEqualTo(typeof(DeferrableContentBridgeIntegrationPopulatedItem));
            await AssertFirstNodeBeforeDuplicate(factory);
            return;
        }

        var root = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[AfterText]!;
        var item = root.OriginalChildren[0];
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(item.Label).IsEqualTo(AfterText);
        await Assert.That(item.CountAtLabelSetter).IsEqualTo(1);
        await Assert.That(item.AddCalls).IsEqualTo(TwoNodes);
        await Assert.That(item.Count).IsEqualTo(TwoNodes);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(item[1].Label).IsEqualTo(OtherLabel);
        await Assert.That(ReferenceEquals(item.LastAdded, item[1])).IsTrue();
    }

    /// <summary>The built-in compiled factory inherits BAML duplicate-member behavior for deferred content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInCompiledFactoryAcceptsReopenedItemsLazilyAsync()
    {
        DeferrableContentBridgeIntegrationPopulatedParent.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
        var original = GetAfterFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(original))).IsEqualTo(FixtureHash);
        var dictionary = new DictionaryRoot();
        await using (var stream = new MemoryStream(AddNodeAfterProperty(original), false))
        {
            LoadWithBuiltInFactory(dictionary, stream);
        }

        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[AfterText]!;
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(TwoNodes);
        var item = root.OriginalChildren[0];
        await Assert.That(item.Label).IsEqualTo(AfterText);
        await Assert.That(item.CountAtLabelSetter).IsEqualTo(1);
        await Assert.That(item.AddCalls).IsEqualTo(TwoNodes);
        await Assert.That(item.Count).IsEqualTo(TwoNodes);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(item[1].Label).IsEqualTo(OtherLabel);
        await Assert.That(ReferenceEquals(item.LastAdded, item[1])).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[AfterText], root)).IsTrue();
    }

    /// <summary>Checks the state reached before the duplicate Items member was rejected.</summary>
    /// <param name="factory">The recording writer factory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFirstNodeBeforeDuplicate(RecordingFactory factory)
    {
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(factory.Items.Count).IsEqualTo(1);
        var item = factory.Items[0];
        await Assert.That(item.Label).IsEqualTo(AfterText);
        await Assert.That(item.CountAtLabelSetter).IsEqualTo(1);
        await Assert.That(item.AddCalls).IsEqualTo(1);
        await Assert.That(item.Count).IsEqualTo(1);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(1);
    }

    /// <summary>Checks one translated node's kind, member and value.</summary>
    /// <param name="node">The observed node.</param>
    /// <param name="kind">The expected kind.</param>
    /// <param name="member">The expected member name.</param>
    /// <param name="value">The expected value.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertNode(Node node, XamlNodeType kind, string? member, string? value)
    {
        await Assert.That(node.Kind).IsEqualTo(kind);
        await Assert.That(node.Member).IsEqualTo(member);
        await Assert.That(node.Value).IsEqualTo(value);
    }

    /// <summary>Extracts the already authenticated SDK fixture from the related tests.</summary>
    /// <returns>The original compiled dictionary.</returns>
    private static byte[] GetAfterFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationPopulatedItemsTests).GetField("AfterFixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        return Convert.FromBase64String((string)field.GetRawConstantValue()!);
    }

    /// <summary>Translates the one retained SDK fragment and reads its raw node sequence.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The raw node observations.</returns>
    private static List<Node> ReadTranslatedNodes(byte[] bytes)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        using var documentStream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        var marker = Convert.FromHexString("257900000026090000000000000000");
        var section = UniqueOffset(bytes, marker);
        var sectionLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        const int sectionHeaderLength = 5;
        const int keyRecordLength = 10;
        var start = section + sectionHeaderLength + keyRecordLength;
        var length = sectionLength - keyRecordLength;
        using var fragment = new MemoryStream(bytes, start, length, false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var translated = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        List<Node> result = [];
        using var reader = translated.GetReader();
        while (reader.Read())
        {
            result.Add(new(reader.NodeType, reader.Type?.UnderlyingType, reader.Member?.Name, reader.Value as string));
        }

        return result;
    }

    /// <summary>Inserts a copy of the SDK node after the scalar property record.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The synthetic repeated-Items document.</returns>
    private static byte[] AddNodeAfterProperty(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("257900000026090000000000000000");
        var nodeMarker = Convert.FromHexString("03020000350600000006000000240B010005666972737499FD363C00000004");
        var propertyMarker = Convert.FromHexString("240B020005616674657299FD");
        var section = UniqueOffset(bytes, sectionMarker);
        _ = UniqueOffset(bytes, nodeMarker);
        var property = UniqueOffset(bytes, propertyMarker);
        var copy = nodeMarker.AsSpan().ToArray();
        var label = copy.AsSpan().IndexOf("first"u8);
        if (label < 0)
        {
            throw new InvalidDataException("The authenticated SDK child label changed.");
        }

        "other"u8.CopyTo(copy.AsSpan(label));
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + 1), length + copy.Length);
        var insertion = property + propertyMarker.Length;
        var result = new byte[bytes.Length + copy.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        copy.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + copy.Length));
        return result;
    }

    /// <summary>Finds exactly one authenticated record marker.</summary>
    /// <param name="bytes">The original SDK bytes.</param>
    /// <param name="marker">The expected record marker.</param>
    /// <returns>The unique offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary without overriding the built-in writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    private static void LoadWithBuiltInFactory(ResourceDictionary dictionary, Stream stream)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Loads a compiled dictionary through the deferred writer boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType(ReaderTypeName, true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod(PopulateMethod, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Records item construction and controls duplicate-member checks.</summary>
    /// <param name="skipDuplicates">Whether duplicate checks are disabled.</param>
    private sealed class RecordingFactory(bool skipDuplicates) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets collection items observed during writer initialization.</summary>
        internal List<DeferrableContentBridgeIntegrationPopulatedItem> Items { get; } = [];

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new() { SkipDuplicatePropertyCheck = skipDuplicates };

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferrableContentBridgeIntegrationPopulatedItem item)
                {
                    Items.Add(item);
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }

    /// <summary>Records one raw XAML node.</summary>
    /// <param name="Kind">The node kind.</param>
    /// <param name="Type">The object type, when present.</param>
    /// <param name="Member">The member name, when present.</param>
    /// <param name="Value">The scalar text, when present.</param>
    private sealed record Node(XamlNodeType Kind, Type? Type, string? Member, string? Value);
}
