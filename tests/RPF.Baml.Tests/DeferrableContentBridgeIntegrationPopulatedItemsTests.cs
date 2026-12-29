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

/// <summary>Checks populated collection-valued items in compiled deferred resources.</summary>
/// <remarks>
/// Three unchanged WPF SDK BAML fixtures were compiled on Fedora. The SDK rejected the
/// attempted two-node generic-only item; the repeated-node control is a protocol mutation.
/// Assertions follow pinned WPF source and are not native runtime receipts.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationPopulatedItemsTests
{
    /// <summary>The SDK output with shared and nonshared populated resources.</summary>
    private const string PopulatedFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUcAAAAAQURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkUGFyZW50IAoAAAZzaGFyZWQfDwAAAAAACENoaWxkcmVuHUUBAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkSXRlbR8MAQABAAAFTGFiZWwdRQIAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWROb2RlHwwCAAIAAAVMYWJlbCAMAQAIdW5zaGFyZWQD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACXsAAAAJgkAAAAAAAAAACYJAQBsAAAAAAEDAAAANQMAAAADAAAACwAANQQAAAAEAAAAAwEAADUFAAAABQAAACQMAQAGbmVzdGVkmf02OwAAAAMCAAA1BgAAAAYAAAAkCwIABWZpcnN0mf02PAAAAAQENQcAAAAGAAAADAQ1CQAAAAQAAAADAAAANQoAAAADAAAACwAANQsAAAAEAAAAAwEAADUMAAAABQAAACQMAQAGbmVzdGVkmf02OwAAAAMCAAA1DQAAAAYAAAAkCwIABWZpcnN0mf02PAAAAAQENQ4AAAAGAAAADAQ1EAAAAAQAAAAENREAAAADAAAAAg==";

    /// <summary>The SDK output with a distinct writable content property.</summary>
    private const string ContentFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29udGVudFBhcmVudCALAAAHY29udGVudB8PAAAAAAAIQ2hpbGRyZW4dQwEAAAA9RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Db250ZW50SXRlbR8PAQABAAAIU2VsZWN0ZWQdRQIAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWROb2RlHwwCAAIAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADY5AAAAJWoAAAAmCQAAAAAAAAAAAwAAADUDAAAAAwAAAAsAADUEAAAABAAAAAMBAAA1BQAAAAUAAAAuAQA1BgAAAAYAAAADAgAAJA4CAAhzZWxlY3RlZJn9NjwAAAAEBDUHAAAABgAAAAwENQkAAAAEAAAABDUKAAAAAwAAAAI=";

    /// <summary>The SDK output with an explicit property after inner content.</summary>
    private const string AfterFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUcAAAAAQURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkUGFyZW50IAkAAAVhZnRlch8PAAAAAAAIQ2hpbGRyZW4dRQEAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWRJdGVtHUUCAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkTm9kZR8MAQACAAAFTGFiZWwfDAIAAQAABUxhYmVsA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANjkAAAAleQAAACYJAAAAAAAAAAADAAAANQMAAAADAAAACwAANQQAAAAEAAAAAwEAADUFAAAABQAAAAMCAAA1BgAAAAYAAAAkCwEABWZpcnN0mf02PAAAAAQkCwIABWFmdGVymf01BwAAAIUAAAAENQgAAAAGAAAADAQ1CgAAAAQAAAAENQsAAAADAAAAAg==";

    /// <summary>The SDK content resource key.</summary>
    private const string ContentKey = "content";

    /// <summary>The authenticated SDK content-section marker.</summary>
    private const string ContentSectionMarker = "256A00000026090000000000000000";

    /// <summary>The SDK content child label.</summary>
    private const string ContentLabel = "selected";

    /// <summary>The hash of the populated SDK output.</summary>
    private const string PopulatedHash = "ecc62ea2acc3be85d17637ba94476783f64929f42ea210ff6e3c577af5d22a13";

    /// <summary>The hash of the content-property SDK output.</summary>
    private const string ContentHash = "06786b5b3d4e68e8dfcaa7946a1b75aa75fafa713f28b5edfc869a4c21647236";

    /// <summary>The hash of the property-after-content SDK output.</summary>
    private const string AfterHash = "b759284994fdfe459e8ffc4f06380ccf8a19514fa110ec96fc25cde7432129a9";

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The property-after-items resource key.</summary>
    private const string AfterKey = "after";

    /// <summary>The first nested node label.</summary>
    private const string FirstLabel = "first";

    /// <summary>The number of shared/unshared lookups.</summary>
    private const int LookupCount = 2;

    /// <summary>The number of nested nodes in the synthetic control.</summary>
    private const int SyntheticCount = 2;

    /// <summary>Inflates a populated generic-only item lazily and preserves sharing and identities.</summary>
    /// <param name="nonshared">Whether to use the nonshared resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PopulatedCollectionItemInflatesLazilyAsync(bool nonshared)
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(PopulatedFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(PopulatedHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var resourceName = nonshared ? "unshared" : SharedKey;
        var first = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[resourceName]!;
        var second = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[resourceName]!;
        var expected = nonshared ? LookupCount : 1;
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.GetterCalls).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
        await CheckSingleItem(first);
        await CheckSingleItem(second);
        await Assert.That(ReferenceEquals(first.OriginalChildren[0], second.OriginalChildren[0])).IsEqualTo(!nonshared);
        await Assert.That(ReferenceEquals(first.OriginalChildren[0][0], second.OriginalChildren[0][0])).IsEqualTo(!nonshared);
    }

    /// <summary>Adds two ordered nested nodes using a synthetic mutation of the SDK resource section.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyntheticRepeatedNodesUseExplicitAddInOrderAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(PopulatedFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(PopulatedHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(AddSyntheticSecondNode(bytes), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[SharedKey]!;
        var item = root.OriginalChildren[0];
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(item.AddCalls).IsEqualTo(SyntheticCount);
        await Assert.That(item.Count).IsEqualTo(SyntheticCount);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(item[1].Label).IsEqualTo("other");
        await Assert.That(ReferenceEquals(item.LastAdded, item[1])).IsTrue();
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(SyntheticCount);
    }

    /// <summary>Defers an explicit inner Add failure and retains the attempted item identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedAddFailureOccursOnlyDuringInflationAsync()
    {
        ResetCounts();
        DeferrableContentBridgeIntegrationPopulatedItem.ThrowAdd = true;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using (var stream = new MemoryStream(Convert.FromBase64String(PopulatedFixture), false))
            {
                Load(dictionary, stream, factory);
            }

            await Assert.That(factory.Writers).IsEqualTo(0);
            await Assert.That(() => _ = dictionary[SharedKey]).Throws<Exception>();
            await Assert.That(factory.Writers).IsEqualTo(1);
            await Assert.That(factory.Roots.Count).IsEqualTo(1);
            await Assert.That(factory.Items.Count).IsEqualTo(1);
            var root = factory.Roots[0];
            var item = factory.Items[0];
            await Assert.That(root.OriginalChildren.Count).IsEqualTo(0);
            await Assert.That(item.AddCalls).IsEqualTo(1);
            await Assert.That(item.Count).IsEqualTo(0);
            await Assert.That(item.LastAdded).IsNotNull();
            await Assert.That(item.LastAdded!.Label).IsEqualTo(FirstLabel);
            await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(1);
        }
        finally
        {
            DeferrableContentBridgeIntegrationPopulatedItem.ThrowAdd = false;
        }
    }

    /// <summary>Replays one content child through the writable property instead of the collection Items.</summary>
    /// <param name="nonshared">Whether synthetic key flags disable deferred-value caching.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContentPropertyChildInflatesLazilyAsync(bool nonshared)
    {
        ResetCounts();
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(GetContentBytes(nonshared), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var first = (DeferrableContentBridgeIntegrationContentParent)dictionary[ContentKey]!;
        var second = (DeferrableContentBridgeIntegrationContentParent)dictionary[ContentKey]!;
        var expected = nonshared ? SyntheticCount : 1;
        await Assert.That(ReferenceEquals(first, second)).IsEqualTo(!nonshared);
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(factory.ContentRoots.Count).IsEqualTo(expected);
        await Assert.That(factory.ContentItems.Count).IsEqualTo(expected);
        await Assert.That(factory.ContentNodes.Count).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationContentParent.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(expected);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(expected);
        for (var index = 0; index < expected; index++)
        {
            await CheckContentResource(factory, index);
        }

        await Assert.That(ReferenceEquals(first.OriginalChildren, second.OriginalChildren)).IsEqualTo(!nonshared);
    }

    /// <summary>Leaves the outer list empty if the content setter fails before the item can be added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentSetterFailurePrecedesOuterListAttachmentAsync()
    {
        ResetCounts();
        var failure = new InvalidOperationException("distinct content setter failure");
        var factory = new RecordingFactory { ContentSetterFailure = failure };
        var dictionary = new DictionaryRoot();
        await using (var stream = new MemoryStream(GetContentBytes(false), false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
        var error = await Assert.That(() => _ = dictionary[ContentKey]).Throws<Exception>();
        await Assert.That(ContainsException(error, failure)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(factory.ContentRoots.Count).IsEqualTo(1);
        await Assert.That(factory.ContentItems.Count).IsEqualTo(1);
        await Assert.That(factory.ContentNodes.Count).IsEqualTo(1);
        var root = factory.ContentRoots[0];
        var item = factory.ContentItems[0];
        await Assert.That(root.ChildrenGetterCalls).IsEqualTo(1);
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(0);
        await Assert.That(item.SelectedSetterCalls).IsEqualTo(1);
        await Assert.That(item.Selected).IsNull();
        await Assert.That(ReferenceEquals(item.LastSelected, factory.ContentNodes[0])).IsTrue();
        await Assert.That(item.AddCalls).IsEqualTo(0);
        await Assert.That(item.Count).IsEqualTo(0);
    }

    /// <summary>Checks the SDK's raw content-member framing and source line order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentPropertyReaderPreservesNodeAndLineOrderAsync()
    {
        var nodes = ReadContentNodes(GetContentBytes(false));
        var start = nodes.IndexOf($"StartObject:{nameof(DeferrableContentBridgeIntegrationContentItem)}@5:5");
        await Assert.That(start >= 0).IsTrue();
        string[] expected =
        [
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationContentItem)}@5:5",
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationContentItem.Selected)}@6:6",
            $"StartObject:{nameof(DeferrableContentBridgeIntegrationPopulatedNode)}@6:6",
            $"StartMember:{nameof(DeferrableContentBridgeIntegrationPopulatedNode.Label)}@6:6",
            $"Value:{ContentLabel}@6:6",
            $"{nameof(XamlNodeType.EndMember)}@6:6",
            $"{nameof(XamlNodeType.EndObject)}@6:60",
            $"{nameof(XamlNodeType.EndMember)}@6:60",
            $"{nameof(XamlNodeType.EndObject)}@6:60",
        ];
        await Assert.That(nodes.Count - start >= expected.Length).IsTrue();
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(nodes[start + index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Leaves unsupported synthetic content-property shapes outside the bounded cohort.</summary>
    /// <param name="variant">The owner, retrieved-child, or second-child mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task UnsupportedContentShapesFallBackBeforeConstructionAsync(int variant)
    {
        ResetCounts();
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(MutateContentShape(GetContentBytes(false), variant), false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Closes inner Items before replaying an SDK property record following the nested node.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyAfterNestedItemsInflatesInSourceOrderAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(AfterFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(AfterHash);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
        var root = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[AfterKey]!;
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(factory.Roots.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(factory.Roots[0], root)).IsTrue();
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        var item = root.OriginalChildren[0];
        await Assert.That(item.Count).IsEqualTo(1);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(item.AddCalls).IsEqualTo(1);
        await Assert.That(item.Label).IsEqualTo(AfterKey);
        await Assert.That(item.LabelSetterCalls).IsEqualTo(1);
        await Assert.That(item.CountAtLabelSetter).IsEqualTo(1);
        await Assert.That(ReferenceEquals(item.LastAdded, item[0])).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[AfterKey], root)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(1);
    }

    /// <summary>Checks the schema content-property guard after removing its serialized record.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyntheticMissingContentRecordStillFallsBackForSchemaContentPropertyAsync()
    {
        ResetCounts();
        var schema = System.Windows.Markup.XamlReader.GetWpfSchemaContext();
        var type = schema.GetXamlType(typeof(DeferrableContentBridgeIntegrationContentItem));
        await Assert.That(type.ContentProperty).IsNotNull();
        await Assert.That(type.ContentProperty!.Name).IsEqualTo(nameof(DeferrableContentBridgeIntegrationContentItem.Selected));
        var bytes = Convert.FromBase64String(ContentFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(ContentHash);
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(RemoveSyntheticContentRecord(bytes), false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedNode.Constructions).IsEqualTo(0);
    }

    /// <summary>Checks one SDK item and its explicit Add observations.</summary>
    /// <param name="root">The inflated parent.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckSingleItem(DeferrableContentBridgeIntegrationPopulatedParent root)
    {
        await Assert.That(ReferenceEquals(root.Children, root.OriginalChildren)).IsTrue();
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        var item = root.OriginalChildren[0];
        await Assert.That(item.Label).IsEqualTo("nested");
        await Assert.That(item.LabelSetterCalls).IsEqualTo(1);
        await Assert.That(item.CountAtLabelSetter).IsEqualTo(0);
        await Assert.That(item.AddCalls).IsEqualTo(1);
        await Assert.That(item.Count).IsEqualTo(1);
        await Assert.That(item[0].Label).IsEqualTo(FirstLabel);
        await Assert.That(ReferenceEquals(item.LastAdded, item[0])).IsTrue();
    }

    /// <summary>Clears observations for the next independent test.</summary>
    private static void ResetCounts()
    {
        DeferrableContentBridgeIntegrationPopulatedParent.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedParent.GetterCalls = 0;
        DeferrableContentBridgeIntegrationPopulatedItem.Constructions = 0;
        DeferrableContentBridgeIntegrationPopulatedNode.Constructions = 0;
        DeferrableContentBridgeIntegrationContentParent.Constructions = 0;
        DeferrableContentBridgeIntegrationContentItem.Constructions = 0;
    }

    /// <summary>Checks one attached item and its single content child by identity.</summary>
    /// <param name="factory">The observations from deferred construction.</param>
    /// <param name="index">The resource's construction index.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckContentResource(RecordingFactory factory, int index)
    {
        var root = factory.ContentRoots[index];
        var item = factory.ContentItems[index];
        var node = factory.ContentNodes[index];
        await Assert.That(root.ChildrenGetterCalls).IsEqualTo(1);
        await Assert.That(root.OriginalChildren.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(root.OriginalChildren[0], item)).IsTrue();
        await Assert.That(item.SelectedSetterCalls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(item.Selected, node)).IsTrue();
        await Assert.That(ReferenceEquals(item.LastSelected, node)).IsTrue();
        await Assert.That(node.Label).IsEqualTo(ContentLabel);
        await Assert.That(item.AddCalls).IsEqualTo(0);
        await Assert.That(item.Count).IsEqualTo(0);
    }

    /// <summary>Authenticates the SDK content fixture and optionally changes only its sharing flag.</summary>
    /// <param name="nonshared">Whether to request a nonshared resource.</param>
    /// <returns>The independent SDK-derived bytes.</returns>
    private static byte[] GetContentBytes(bool nonshared)
    {
        var bytes = Convert.FromBase64String(ContentFixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(ContentHash)))
        {
            throw new InvalidDataException("The authenticated SDK content fixture changed.");
        }

        if (nonshared)
        {
            var section = UniqueOffset(bytes, Convert.FromHexString(ContentSectionMarker));
            const int sharedSetOffset = 14;
            bytes[section + sharedSetOffset] = 1;
        }

        return bytes;
    }

    /// <summary>Reads translated SDK content nodes and their reader line coordinates.</summary>
    /// <param name="bytes">The authenticated SDK output.</param>
    /// <returns>The ordered node and coordinate descriptions.</returns>
    private static List<string> ReadContentNodes(byte[] bytes)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var documentStream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(documentStream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new DictionaryRoot(), binary], null)!;
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        var section = UniqueOffset(bytes, Convert.FromHexString(ContentSectionMarker));
        const int firstValueOffset = 15;
        const int sectionLengthOffset = 1;
        const int keyRecordLength = 10;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + sectionLengthOffset)) - keyRecordLength;
        using var fragment = new MemoryStream(bytes, section + firstValueOffset, length, false);
        var parser = type.GetMethod("CreateFragmentReader", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, [fragment])!;
        var nodes = (XamlNodeList)type.GetMethod("ReadCompiledNodes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(parser, [System.Windows.Markup.XamlReader.GetWpfSchemaContext()])!;
        List<string> result = [];
        using var reader = nodes.GetReader();
        var line = (IXamlLineInfo)reader;
        if (!line.HasLineInfo)
        {
            throw new InvalidDataException("The SDK content fragment lost its line information.");
        }

        while (reader.Read())
        {
            var node = reader.NodeType switch
            {
                XamlNodeType.StartObject => $"StartObject:{reader.Type.UnderlyingType.Name}",
                XamlNodeType.StartMember => $"StartMember:{reader.Member.Name}",
                XamlNodeType.Value => $"Value:{reader.Value}",
                _ => reader.NodeType.ToString(),
            };
            result.Add($"{node}@{line.LineNumber}:{line.LinePosition}");
        }

        return result;
    }

    /// <summary>Creates one explicit unsupported mutation of the SDK content fragment.</summary>
    /// <param name="bytes">The authenticated SDK output.</param>
    /// <param name="variant">The mutation selector.</param>
    /// <returns>The synthetic protocol document.</returns>
    private static byte[] MutateContentShape(byte[] bytes, int variant)
    {
        const int wrongOwner = 0;
        const int retrievedChild = 1;
        const int secondChild = 2;
        const int contentMemberOffset = 1;
        const int childFlagsOffset = 3;
        const byte retrievedFlag = 2;
        var content = UniqueOffset(bytes, Convert.FromHexString("2E010035060000000600000003020000"));
        var childMarker = Convert.FromHexString("03020000240E02000873656C656374656499FD363C00000004");
        var child = UniqueOffset(bytes, childMarker);
        return variant switch
        {
            wrongOwner => ReplaceContentByte(bytes, content + contentMemberOffset, 0),
            retrievedChild => ReplaceContentByte(bytes, child + childFlagsOffset, retrievedFlag),
            secondChild => InsertSecondContentChild(bytes, child, childMarker),
            _ => throw new ArgumentOutOfRangeException(nameof(variant)),
        };
    }

    /// <summary>Changes one field in a synthetic content fragment.</summary>
    /// <param name="bytes">The mutable SDK copy.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="value">The replacement byte.</param>
    /// <returns>The mutated copy.</returns>
    private static byte[] ReplaceContentByte(byte[] bytes, int offset, byte value)
    {
        bytes[offset] = value;
        return bytes;
    }

    /// <summary>Inserts a second SDK child and expands the bounded resource section.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <param name="child">The original child record offset.</param>
    /// <param name="record">The complete original child record sequence.</param>
    /// <returns>The synthetic two-child document.</returns>
    private static byte[] InsertSecondContentChild(byte[] bytes, int child, byte[] record)
    {
        var section = UniqueOffset(bytes, Convert.FromHexString(ContentSectionMarker));
        const int sectionLengthOffset = 1;
        var insertion = child + record.Length;
        var result = new byte[bytes.Length + record.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        record.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + record.Length));
        var length = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + sectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + sectionLengthOffset), length + record.Length);
        return result;
    }

    /// <summary>Finds the distinct setter failure in an exception chain.</summary>
    /// <param name="error">The outer error.</param>
    /// <param name="expected">The original setter failure.</param>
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

    /// <summary>Duplicates a nested node record and updates its containing section offsets.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The synthetic two-node document.</returns>
    private static byte[] AddSyntheticSecondNode(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("25EC00000026090000000000000000260901006C0000000001");
        var nodeMarker = Convert.FromHexString("03020000350600000006000000240B020005666972737499FD363C00000004");
        var section = UniqueOffset(bytes, sectionMarker);
        var node = UniqueOffset(bytes, nodeMarker);
        var copy = nodeMarker.AsSpan().ToArray();
        var textOffset = copy.AsSpan().IndexOf("first"u8);
        if (textOffset < 0)
        {
            throw new InvalidDataException("The authenticated nested node text changed.");
        }

        "other"u8.CopyTo(copy.AsSpan(textOffset));
        const int lengthOffset = 1;
        const int secondKeyOffset = 19;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + lengthOffset));
        var key = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + lengthOffset), length + copy.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + secondKeyOffset), key + copy.Length);
        var insertion = node + nodeMarker.Length;
        var result = new byte[bytes.Length + copy.Length];
        bytes.AsSpan(0, insertion).CopyTo(result);
        copy.CopyTo(result.AsSpan(insertion));
        bytes.AsSpan(insertion).CopyTo(result.AsSpan(insertion + copy.Length));
        return result;
    }

    /// <summary>Removes the SDK content-property record while preserving its schema metadata.</summary>
    /// <param name="bytes">The original SDK output.</param>
    /// <returns>The synthetic bounded document.</returns>
    private static byte[] RemoveSyntheticContentRecord(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString(ContentSectionMarker);
        var recordMarker = Convert.FromHexString("2E010035060000000600000003020000");
        var section = UniqueOffset(bytes, sectionMarker);
        var record = UniqueOffset(bytes, recordMarker);
        const int removedBytes = 3;
        const int lengthOffset = 1;
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + lengthOffset));
        var result = new byte[bytes.Length - removedBytes];
        bytes.AsSpan(0, record).CopyTo(result);
        bytes.AsSpan(record + removedBytes).CopyTo(result.AsSpan(record));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + lengthOffset), length - removedBytes);
        return result;
    }

    /// <summary>Finds exactly one authenticated compiler-output marker.</summary>
    /// <param name="bytes">The original output.</param>
    /// <param name="marker">The record marker.</param>
    /// <returns>The unique marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK record marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary through the deferred writer boundary.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts writers and captures initialized fixture instances.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets or sets an optional content setter failure.</summary>
        internal Exception? ContentSetterFailure { get; init; }

        /// <summary>Gets inflated content-parent instances.</summary>
        internal List<DeferrableContentBridgeIntegrationContentParent> ContentRoots { get; } = [];

        /// <summary>Gets inflated content-item instances.</summary>
        internal List<DeferrableContentBridgeIntegrationContentItem> ContentItems { get; } = [];

        /// <summary>Gets inflated content-node instances.</summary>
        internal List<DeferrableContentBridgeIntegrationPopulatedNode> ContentNodes { get; } = [];

        /// <summary>Gets inflated parent instances.</summary>
        internal List<DeferrableContentBridgeIntegrationPopulatedParent> Roots { get; } = [];

        /// <summary>Gets inflated collection item instances.</summary>
        internal List<DeferrableContentBridgeIntegrationPopulatedItem> Items { get; } = [];

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is DeferrableContentBridgeIntegrationPopulatedParent root)
                {
                    Roots.Add(root);
                }

                if (args.Instance is DeferrableContentBridgeIntegrationPopulatedItem item)
                {
                    Items.Add(item);
                }

                if (args.Instance is DeferrableContentBridgeIntegrationContentParent contentRoot)
                {
                    ContentRoots.Add(contentRoot);
                }

                if (args.Instance is DeferrableContentBridgeIntegrationContentItem contentItem)
                {
                    contentItem.SelectedFailure = ContentSetterFailure;
                    ContentItems.Add(contentItem);
                }

                if (args.Instance is DeferrableContentBridgeIntegrationPopulatedNode node)
                {
                    ContentNodes.Add(node);
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
