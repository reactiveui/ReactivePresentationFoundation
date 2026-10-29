// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml.Tests;

/// <summary>Verifies lifecycle and markup extension behavior in compiled deferred resources.</summary>
public sealed partial class DeferredResourceParityTests
{
    /// <summary>Microsoft WPF SDK output for deferred extension and initialized payload entries.</summary>
    private const string MarkupFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdJAAAAAAeRGVmZXJyZWRGaXh0dXJlLlByb2JlRXh0ZW5zaW9uIA0AAAlleHRlbnNpb24dKAEAAAAiRGVmZXJyZWRGaXh0dXJlLkluaXRpYWxpemVkUGF5bG9hZCAPAQALaW5pdGlhbGl6ZWQfCwAAAQAABFRleHQD9P0ANhUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANlcAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANo4AAAAlRgAAACYJAAAAAAAAAAAmCQEAEwAAAAAAAwAAADUCAAAABAAAAAQ2GQAAAAMBAAA1AwAAAAQAAAAkCwAABXJlYWR5mf02MQAAAAQENQQAAAADAAAAAg==";

    /// <summary>Initializes a resource only on lookup and honors the XAML lifecycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredValueRunsInitializationAroundPropertiesAsync()
    {
        DeferredFixture.InitializedPayload.Log = string.Empty;
        var dictionary = LoadMarkupDictionary();
        var before = DeferredFixture.InitializedPayload.Log;
        var value = dictionary["initialized"];
        var after = DeferredFixture.InitializedPayload.Log;

        await Assert.That(before).IsEqualTo(string.Empty);
        await Assert.That(value).IsTypeOf<DeferredFixture.InitializedPayload>();
        await Assert.That(after).IsEqualTo("begin;set;end;");
    }

    /// <summary>A root markup extension receives writer context and provides the resource value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredMarkupExtensionProvidesValueWithDictionaryContextAsync()
    {
        DeferredFixture.ProbeExtension.HasTarget = false;
        DeferredFixture.ProbeExtension.Root = null;
        var dictionary = LoadMarkupDictionary();
        var before = DeferredFixture.ProbeExtension.Root;
        var value = dictionary["extension"];
        var hasTarget = DeferredFixture.ProbeExtension.HasTarget;
        var targetObject = DeferredFixture.ProbeExtension.TargetObject;
        var targetProperty = DeferredFixture.ProbeExtension.TargetProperty;
        var root = DeferredFixture.ProbeExtension.Root;

        await Assert.That(before).IsNull();
        await Assert.That(ReferenceEquals(value, DeferredFixture.ProbeExtension.Sentinel)).IsTrue();
        await Assert.That(hasTarget).IsTrue();
        await Assert.That(targetObject).IsNull();
        await Assert.That(targetProperty).IsNull();
        await Assert.That(ReferenceEquals(root, dictionary)).IsTrue();
    }

    /// <summary>Loads the compiled fixture while allowing its input stream to close.</summary>
    /// <returns>The loaded dictionary.</returns>
    private static DeferredFixture.DictionaryRoot LoadMarkupDictionary()
    {
        var dictionary = new DeferredFixture.DictionaryRoot();
        using var stream = new MemoryStream(Convert.FromBase64String(MarkupFixture));
        new BamlComponentLoader().Load(dictionary, stream);
        return dictionary;
    }
}
