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

/// <summary>Checks complex and list properties following nested implicit Items in deferred BAML.</summary>
/// <remarks>Both dictionaries are unchanged WPF SDK output compiled on Fedora. Assertions are source-derived.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationComplexAfterItemsTests
{
    /// <summary>The SDK dictionary with shared and nonshared complex-after-Items resources.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUoAAAAARERlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29tcGxleEFmdGVyUGFyZW50IAoAAAZzaGFyZWQfDwAAAAAACENoaWxkcmVuHUgBAAAAQkRlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29tcGxleEFmdGVySXRlbR1FAgAAAD9EZWZlcnJlZEZpeHR1cmUuRGVmZXJyYWJsZUNvbnRlbnRCcmlkZ2VJbnRlZ3JhdGlvblBvcHVsYXRlZE5vZGUfDAEAAgAABUxhYmVsHw0CAAEAAAZEZXRhaWwfDQMAAQAABkV4dHJhcyAMAQAIdW5zaGFyZWQD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACWAAQAAJgkAAAAAAAAAACYJAQC2AAAAAAEDAAAANQMAAAADAAAACwAANQQAAAAEAAAAAwEAADUFAAAABQAAAAMCAAA1BgAAAAYAAAAkDgEACGltcGxpY2l0mf02PAAAAAQHAgA1BwAAAAYAAAADAgAANQgAAAAHAAAAJAwBAAZkZXRhaWyZ/TY9AAAABAgLAwA1CgAAAAYAAAADAgAANQsAAAAHAAAAJAsBAAVleHRyYZn9Nj0AAAAEDAQ1DQAAAAYAAAAMBDUPAAAABAAAAAMAAAA1EAAAAAMAAAALAAA1EQAAAAQAAAADAQAANRIAAAAFAAAAAwIAADUTAAAABgAAACQOAQAIaW1wbGljaXSZ/TY8AAAABAcCADUUAAAABgAAAAMCAAA1FQAAAAcAAAAkDAEABmRldGFpbJn9Nj0AAAAECAsDADUXAAAABgAAAAMCAAA1GAAAAAcAAAAkCwEABWV4dHJhmf02PQAAAAQMBDUaAAAABgAAAAwENRwAAAAEAAAABDUdAAAAAwAAAAI=";

    /// <summary>The SDK dictionary with an unsupported dictionary property after Items.</summary>
    private const string MapFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUoAAAAARERlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29tcGxleEFmdGVyUGFyZW50IAcAAANtYXAfDwAAAAAACENoaWxkcmVuHUgBAAAAQkRlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29tcGxleEFmdGVySXRlbR1FAgAAAD9EZWZlcnJlZEZpeHR1cmUuRGVmZXJyYWJsZUNvbnRlbnRCcmlkZ2VJbnRlZ3JhdGlvblBvcHVsYXRlZE5vZGUfDAEAAgAABUxhYmVsHwoCAAEAAANNYXAcWgYAVlN5c3RlbS5Db2xsZWN0aW9ucywgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iMDNmNWY3ZjExZDUwYTNhHZYCAwAGAI4CU3lzdGVtLkNvbGxlY3Rpb25zLkdlbmVyaWMuRGljdGlvbmFyeWAyW1tTeXN0ZW0uU3RyaW5nLCBTeXN0ZW0uUnVudGltZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iMDNmNWY3ZjExZDUwYTNhXSxbRGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWROb2RlLCBGaXh0dXJlLCBWZXJzaW9uPTEuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49bnVsbF1dIAcBAANLZXkD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACWrAAAAJgkAAAAAAAAAAAMAAAA1AwAAAAMAAAALAAA1BAAAAAQAAAADAQAANQUAAAAFAAAAAwIAADUGAAAABgAAACQOAQAIaW1wbGljaXSZ/TY8AAAABA0CADUHAAAABgAAAAMDAAIDAgAANQgAAAAHAAAAGQgEbm9kZQEAJAwBAAZtYXBwZWSZ/TZKAAAABAQ1CQAAAAcAAAAOBDUKAAAABgAAAAwENQwAAAAEAAAABDUNAAAAAwAAAAI=";

    /// <summary>The hash of the unchanged SDK complex-property output.</summary>
    private const string FixtureHash = "97129499c4c8f2e708acdaa77c2b52845c3b9e9a99b3215eb121ed2a5a43642d";

    /// <summary>The hash of the unchanged SDK dictionary-property output.</summary>
    private const string MapHash = "e739f138d19a58694bfc59bc304220ed3560cb6352865bafb121ae30bb1b4e76";

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The implicit item label.</summary>
    private const string ImplicitLabel = "implicit";

    /// <summary>The explicit object label.</summary>
    private const string DetailLabel = "detail";

    /// <summary>The explicit list child label.</summary>
    private const string ExtraLabel = "extra";

    /// <summary>The number of lookups.</summary>
    private const int LookupCount = 2;

    /// <summary>The number of nodes constructed per resource.</summary>
    private const int NodesPerResource = 3;

    /// <summary>Replays object and retrieved-list properties after nested Items, preserving identity and timing.</summary>
    /// <param name="nonshared">Whether to inflate the nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ComplexAndListPropertiesAfterItemsInflateLazilyAsync(bool nonshared)
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : SharedKey;
        var first = (DeferrableContentBridgeIntegrationComplexAfterParent)dictionary[resourceName]!;
        var second = (DeferrableContentBridgeIntegrationComplexAfterParent)dictionary[resourceName]!;
        var expected = nonshared ? LookupCount : 1;
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.GetterCalls).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(expected * NodesPerResource);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await CheckResource(first);
        if (nonshared)
        {
            await CheckResource(second);
        }

        await Assert.That(ReferenceEquals(first.OriginalChildren[0], second.OriginalChildren[0])).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren[0].OriginalExtras, second.OriginalChildren[0].OriginalExtras)).IsEqualTo(!nonshared);
    }

    /// <summary>Checks the raw ordering around nested Items, Detail, and retrieved Extras.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SdkNodeStreamClosesItemsBeforeObjectAndListPropertiesAsync()
    {
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var nodes = ReadFirstResourceNodes(bytes);
        var start = nodes.IndexOf($"StartObject:{nameof(DeferrableContentBridgeIntegrationComplexAfterItem)}");
        await Assert.That(start >= 0).IsTrue();
        string[] expected =
        [
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationComplexAfterItem)}",
            $"StartMember:{XamlLanguage.Items.Name}",
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationPopulatedNode)}",
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationPopulatedNode.Label)}",
            $"Value:{ImplicitLabel}",
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
            nameof(XamlNodeType.EndMember),
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationComplexAfterItem.Detail)}",
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationPopulatedNode)}",
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationPopulatedNode.Label)}",
            $"Value:{DetailLabel}",
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
            nameof(XamlNodeType.EndMember),
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationComplexAfterItem.Extras)}",
            "GetObject",
            $"StartMember:{XamlLanguage.Items.Name}",
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationPopulatedNode)}",
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationPopulatedNode.Label)}",
            $"Value:{ExtraLabel}",
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject),
            nameof(XamlNodeType.EndMember),
            nameof(XamlNodeType.EndObject)
        ];
        await Assert.That(nodes.Count - start >= expected.Length).IsTrue();
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(nodes[start + index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Leaves the SDK dictionary-property shape outside the bounded collection cohort.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionaryPropertyAfterItemsFallsBackBeforeConstructionAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(MapFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(MapHash);
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Inflates a synthetic ConnectionId inside implicit Items without eagerly constructing objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyntheticConnectionInsideItemsInflatesLazilyAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(InsertSyntheticConnection(bytes), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationComplexAfterParent)dictionary[SharedKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationComplexAfterItem.Constructions).IsEqualTo(1);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(NodesPerResource);
        await CheckResource(root);
    }

    /// <summary>Checks one resource's nested Add, object setter and retrieved-list identities.</summary>
    /// <param name="root">The inflated resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckResource(DeferrableContentBridgeIntegrationComplexAfterParent root)
    {
        await Assert.That(ReferenceEquals(root.Children, root.OriginalChildren)).IsTrue();
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        var item = root.OriginalChildren[0];
        await Assert.That(item.AddCalls).IsEqualTo(1);
        await Assert.That(item.Count).IsEqualTo(1);
        await Assert.That(item[0].Label).IsEqualTo(ImplicitLabel);
        await Assert.That(item.DetailSetterCalls).IsEqualTo(1);
        await Assert.That(item.CountAtDetailSetter).IsEqualTo(1);
        await Assert.That(item.Detail).IsNotNull();
        await Assert.That(item.Detail!.Label).IsEqualTo(DetailLabel);
        await Assert.That(item.ExtrasGetterCalls).IsEqualTo(1);
        await Assert.That(item.CountAtExtrasGetter).IsEqualTo(1);
        await Assert.That(item.HadDetailAtExtrasGetter).IsTrue();
        await Assert.That(ReferenceEquals(item.Extras, item.OriginalExtras)).IsTrue();
        await Assert.That(item.OriginalExtras.Count).IsEqualTo(1);
        await Assert.That(item.OriginalExtras[0].Label).IsEqualTo(ExtraLabel);
    }

    /// <summary>Resets fixture observations.</summary>
    private static void ResetCounts()
    {
        DeferrableContentBridgeIntegrationComplexAfterParent.Constructions = 0;
        DeferrableContentBridgeIntegrationComplexAfterParent.GetterCalls = 0;
        DeferrableContentBridgeIntegrationComplexAfterItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
    }

    /// <summary>Reads raw translated nodes for the first bounded SDK resource.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The ordered node descriptions.</returns>
    private static List<string> ReadFirstResourceNodes(byte[] bytes)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var documentStream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        var marker = Convert.FromHexString("25800100002609000000000000000026090100B60000000001");
        var section = UniqueOffset(bytes, marker);
        const int firstValueOffset = 25;
        const int secondKeyOffset = 19;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        using var fragment = new MemoryStream(bytes, section + firstValueOffset, length, false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        List<string> result = [];
        using var reader = nodes.GetReader();
        while (reader.Read())
        {
            result.Add(DescribeNode(reader));
        }

        return result;
    }

    /// <summary>Describes one node with its relevant type, member or value.</summary>
    /// <param name="reader">The reader positioned at the node.</param>
    /// <returns>The stable node description.</returns>
    private static string DescribeNode(System.Xaml.XamlReader reader) => reader.NodeType switch
    {
        XamlNodeType.StartObject => $"StartObject:{reader.Type.UnderlyingType.Name}",
        XamlNodeType.StartMember => $"StartMember:{reader.Member.Name}",
        XamlNodeType.Value => $"Value:{reader.Value}",
        _ => reader.NodeType.ToString(),
    };

    /// <summary>Inserts a ConnectionId record while implicit Items is open.</summary>
    /// <param name="bytes">The authenticated SDK output.</param>
    /// <returns>The synthetic document.</returns>
    private static byte[] InsertSyntheticConnection(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("25800100002609000000000000000026090100B60000000001");
        var nodeMarker = Convert.FromHexString("03020000350600000006000000240E010008696D706C6963697499FD363C00000004");
        var section = UniqueOffset(bytes, sectionMarker);
        var node = UniqueOffset(bytes, nodeMarker);
        byte[] record = [45, 0, 0, 0, 0];
        const int lengthOffset = 1;
        const int secondKeyOffset = 19;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + lengthOffset));
        var key = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + lengthOffset), length + record.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset), key + record.Length);
        var insertion = node + nodeMarker.Length;
        var result = new byte[bytes.Length + record.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        record.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + record.Length));
        return result;
    }

    /// <summary>Finds one unique SDK output marker.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <param name="marker">The expected record marker.</param>
    /// <returns>The unique marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary through a deferred writer boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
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
