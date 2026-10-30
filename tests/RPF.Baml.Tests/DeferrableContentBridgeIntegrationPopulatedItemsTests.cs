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

    /// <summary>The SDK output with a distinct content-property override.</summary>
    private const string ContentFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uQ29udGVudFBhcmVudCALAAAHY29udGVudB8PAAAAAAAIQ2hpbGRyZW4dQwEAAAA9RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Db250ZW50SXRlbR8PAQABAAAIU2VsZWN0ZWQdRQIAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWROb2RlHwwCAAIAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADY5AAAAJWoAAAAmCQAAAAAAAAAAAwAAADUDAAAAAwAAAAsAADUEAAAABAAAAAMBAAA1BQAAAAUAAAAuAQA1BgAAAAYAAAADAgAAJA4CAAhzZWxlY3RlZJn9NjwAAAAEBDUHAAAABgAAAAwENQkAAAAEAAAABDUKAAAAAwAAAAI=";

    /// <summary>The SDK output with an explicit property after inner content.</summary>
    private const string AfterFixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUcAAAAAQURlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkUGFyZW50IAkAAAVhZnRlch8PAAAAAAAIQ2hpbGRyZW4dRQEAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25Qb3B1bGF0ZWRJdGVtHUUCAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUG9wdWxhdGVkTm9kZR8MAQACAAAFTGFiZWwfDAIAAQAABUxhYmVsA/T9ADUBAAAAFQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA1AgAAAAIAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANjkAAAAleQAAACYJAAAAAAAAAAADAAAANQMAAAADAAAACwAANQQAAAAEAAAAAwEAADUFAAAABQAAAAMCAAA1BgAAAAYAAAAkCwEABWZpcnN0mf02PAAAAAQkCwIABWFmdGVymf01BwAAAIUAAAAENQgAAAAGAAAADAQ1CgAAAAQAAAAENQsAAAADAAAAAg==";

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
        var key = nonshared ? "unshared" : SharedKey;
        var first = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[key]!;
        var second = (DeferrableContentBridgeIntegrationPopulatedParent)dictionary[key]!;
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

    /// <summary>Leaves the content-property override outside the bounded cohort.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentPropertyRecordFallsBackBeforeConstructionAsync()
    {
        ResetCounts();
        var bytes = Convert.FromBase64String(ContentFixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(ContentHash);
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationContentItem.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferrableContentBridgeIntegrationPopulatedItem.Constructions).IsEqualTo(0);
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
        var sectionMarker = Convert.FromHexString("256A00000026090000000000000000");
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

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
