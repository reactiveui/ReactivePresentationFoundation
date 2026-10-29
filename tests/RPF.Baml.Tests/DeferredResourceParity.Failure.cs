// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml.Tests;

/// <summary>Checks failure behavior of compiled deferred resources.</summary>
public sealed partial class DeferredResourceParityTests
{
    /// <summary>The value supplied by a lower-priority merged dictionary.</summary>
    private const string LowerValue = "lower";

    /// <summary>Microsoft WPF SDK output for a keyed throwing payload.</summary>
    private const string FailureFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdJQAAAAAfRGVmZXJyZWRGaXh0dXJlLlRocm93aW5nUGF5bG9hZCALAAAHcGF5bG9hZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACUZAAAAJgkAAAAAAAAAAAMAAAA2uwAAAAQ20QAAAAQ25QAAAAI=";

    /// <summary>Microsoft WPF SDK output for a nonshared throwing payload.</summary>
    private const string UnsharedFailureFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdJQAAAAAfRGVmZXJyZWRGaXh0dXJlLlRocm93aW5nUGF5bG9hZCALAAAHcGF5bG9hZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACUZAAAAJgkAAAAAAAAAAQMAAAA2uwAAAAQ24QAAAAQ29gAAAAI=";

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
        await Assert.That(dictionary.Contains(PayloadKey)).IsFalse();
        await Assert.That(dictionary.Count).IsEqualTo(1);
    }

    /// <summary>A failed nonshared entry remains counted but becomes unavailable without retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedNonsharedEntryIsUnavailableAndCanBeReplacedAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var dictionary = LoadUnsharedFailureDictionary();
        var before = dictionary.Contains(PayloadKey);
        await Assert.That(() => dictionary[PayloadKey]).Throws<Exception>();
        var attempts = DeferredFixture.ThrowingPayload.Attempts;
        var contains = dictionary.Contains(PayloadKey);
        var count = dictionary.Count;
        var second = dictionary[PayloadKey];
        var attemptsAfterSecond = DeferredFixture.ThrowingPayload.Attempts;
        var replacement = new object();
        dictionary[PayloadKey] = replacement;
        var replaced = dictionary[PayloadKey];

        await Assert.That(before).IsTrue();
        await Assert.That(attempts).IsEqualTo(1);
        await Assert.That(contains).IsFalse();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(second).IsNull();
        await Assert.That(attemptsAfterSecond).IsEqualTo(1);
        await Assert.That(ReferenceEquals(replaced, replacement)).IsTrue();
        await Assert.That(dictionary.Contains(PayloadKey)).IsTrue();
    }

    /// <summary>A failed nonshared entry is enumerated as null until it is explicitly removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedNonsharedEntryRemainsEnumerableAndRemovableAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var dictionary = LoadUnsharedFailureDictionary();
        await Assert.That(() => dictionary[PayloadKey]).Throws<Exception>();
        var enumerator = dictionary.GetEnumerator();
        var moved = enumerator.MoveNext();
        var key = enumerator.Key;
        var value = enumerator.Value;
        var beforeRemoval = dictionary.Count;
        dictionary.Remove(PayloadKey);

        await Assert.That(moved).IsTrue();
        await Assert.That(key).IsEqualTo(PayloadKey);
        await Assert.That(value).IsNull();
        await Assert.That(beforeRemoval).IsEqualTo(1);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Contains(PayloadKey)).IsFalse();
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>A failed winning merged dictionary yields to an earlier merged dictionary on later lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedMergedEntryFallsBackToEarlierDictionaryAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var winner = LoadUnsharedFailureDictionary();
        var lower = new System.Windows.ResourceDictionary { [PayloadKey] = LowerValue };
        var root = new System.Windows.ResourceDictionary();
        root.MergedDictionaries.Add(lower);
        root.MergedDictionaries.Add(winner);

        await Assert.That(() => root[PayloadKey]).Throws<Exception>();
        var ownerContains = winner.Contains(PayloadKey);
        var rootContains = root.Contains(PayloadKey);
        var value = root[PayloadKey];
        var direct = winner[PayloadKey];

        await Assert.That(ownerContains).IsFalse();
        await Assert.That(rootContains).IsTrue();
        await Assert.That(value).IsEqualTo(LowerValue);
        await Assert.That(direct).IsNull();
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>A sole failed merged entry returns null without retry on a later lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedOnlyMergedEntryReturnsNullOnLaterLookupAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var child = LoadUnsharedFailureDictionary();
        var root = new System.Windows.ResourceDictionary();
        root.MergedDictionaries.Add(child);

        await Assert.That(() => root[PayloadKey]).Throws<Exception>();
        var contains = root.Contains(PayloadKey);
        var value = root[PayloadKey];

        await Assert.That(contains).IsFalse();
        await Assert.That(value).IsNull();
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>A failed local entry continues to shadow its owner's merged dictionaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedLocalEntryDoesNotFallBackToOwnMergedDictionaryAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var root = LoadUnsharedFailureDictionary();
        var lower = new System.Windows.ResourceDictionary { [PayloadKey] = LowerValue };
        root.MergedDictionaries.Add(lower);

        await Assert.That(() => root[PayloadKey]).Throws<Exception>();
        var contains = root.Contains(PayloadKey);
        var value = root[PayloadKey];

        await Assert.That(contains).IsFalse();
        await Assert.That(value).IsNull();
        await Assert.That(lower.Contains(PayloadKey)).IsTrue();
        await Assert.That(lower[PayloadKey]).IsEqualTo(LowerValue);
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>Fallback remains inside the winning branch before searching earlier branches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedNestedEntryFallsBackWithinWinningBranchAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var winner = LoadUnsharedFailureDictionary();
        var branch = new System.Windows.ResourceDictionary();
        branch.MergedDictionaries.Add(new() { [PayloadKey] = "branch-lower" });
        branch.MergedDictionaries.Add(winner);
        var root = new System.Windows.ResourceDictionary();
        root.MergedDictionaries.Add(new() { [PayloadKey] = "root-lower" });
        root.MergedDictionaries.Add(branch);

        await Assert.That(() => root[PayloadKey]).Throws<Exception>();
        var value = root[PayloadKey];

        await Assert.That(winner.Contains(PayloadKey)).IsFalse();
        await Assert.That(value).IsEqualTo("branch-lower");
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>Loads the native compiled nonshared failure fixture.</summary>
    /// <returns>The dictionary retaining its deferred entry.</returns>
    private static DeferredFixture.DictionaryRoot LoadUnsharedFailureDictionary()
    {
        var dictionary = new DeferredFixture.DictionaryRoot();
        using var stream = new MemoryStream(Convert.FromBase64String(UnsharedFailureFixture));
        new BamlComponentLoader().Load(dictionary, stream);
        return dictionary;
    }
}
