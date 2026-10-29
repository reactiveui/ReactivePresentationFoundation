// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml.Tests;

/// <summary>Checks failure behavior of compiled deferred resources.</summary>
public sealed partial class DeferredResourceParityTests
{
    /// <summary>Microsoft WPF SDK output for a keyed throwing payload.</summary>
    private const string FailureFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdJQAAAAAfRGVmZXJyZWRGaXh0dXJlLlRocm93aW5nUGF5bG9hZCALAAAHcGF5bG9hZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACUZAAAAJgkAAAAAAAAAAAMAAAA2uwAAAAQ20QAAAAQ25QAAAAI=";

    /// <summary>After a failed construction WPF returns null for the retained entry without retrying.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedSharedConstructionIsNotRetriedAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using var stream = new MemoryStream(Convert.FromBase64String(FailureFixture));
        new BamlComponentLoader().Load(dictionary, stream);

        await Assert.That(() => dictionary[PayloadKey]).Throws<Exception>();
        var afterFirst = DeferredFixture.ThrowingPayload.Attempts;
        var second = dictionary[PayloadKey];
        var afterSecond = DeferredFixture.ThrowingPayload.Attempts;

        await Assert.That(afterFirst).IsEqualTo(1);
        await Assert.That(second).IsNull();
        await Assert.That(afterSecond).IsEqualTo(1);
        await Assert.That(dictionary.Contains(PayloadKey)).IsTrue();
    }
}
