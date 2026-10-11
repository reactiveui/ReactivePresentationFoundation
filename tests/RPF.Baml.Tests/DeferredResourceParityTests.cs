// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace RPF.Baml.Tests;

/// <summary>Checks deferred resource behavior against a Microsoft WPF SDK fixture.</summary>
[NotInParallel]
public sealed partial class DeferredResourceParityTests
{
    /// <summary>The fixture resource key.</summary>
    private const string PayloadKey = "payload";

    /// <summary>The number of repeated requests.</summary>
    private const int Two = 2;

    /// <summary>The source line for the nonshared fixture.</summary>
    private const byte NonsharedSourceLine = 34;

    /// <summary>Microsoft WPF SDK compiled dictionary with a keyed payload.</summary>
    private const string Fixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdHQAAAAAXRGVmZXJyZWRGaXh0dXJlLlBheWxvYWQgCwAAB3BheWxvYWQD9P0ANhUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANlcAAAAUJwVsb2NhbB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANo4AAAAlHQAAACYJAAAAAAAAAAADAAAANQIAAAAEAAAABDYSAAAABDUDAAAAAwAAAAI=";

    /// <summary>Metadata does not construct the resource and lookup caches the shared value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompiledDictionaryDefersConstructionAndSharesLookupAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = LoadDictionary();
        var afterLoad = DeferredFixture.Payload.Constructions;
        var count = dictionary.Count;
        var contains = dictionary.Contains(PayloadKey);
        var keyCount = dictionary.Keys.Count;
        var afterMetadata = DeferredFixture.Payload.Constructions;
        var first = dictionary[PayloadKey];
        var second = dictionary[PayloadKey];
        var afterLookup = DeferredFixture.Payload.Constructions;

        await Assert.That(afterLoad).IsEqualTo(0);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(contains).IsTrue();
        await Assert.That(keyCount).IsEqualTo(1);
        await Assert.That(afterMetadata).IsEqualTo(0);
        await Assert.That(first).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(afterLookup).IsEqualTo(1);
    }

    /// <summary>Compiled x:Shared=false entries construct a fresh value for each lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonsharedCompiledEntryCreatesEachValueOnLookupAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = LoadDictionary(shared: false);
        var afterLoad = DeferredFixture.Payload.Constructions;
        var contains = dictionary.Contains(PayloadKey);
        var first = dictionary[PayloadKey];
        var second = dictionary[PayloadKey];
        var afterLookup = DeferredFixture.Payload.Constructions;

        await Assert.That(afterLoad).IsEqualTo(0);
        await Assert.That(contains).IsTrue();
        await Assert.That(first).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(second).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(afterLookup).IsEqualTo(Two);
    }

    /// <summary>Replacing a deferred entry does not instantiate its discarded value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementBeforeLookupDiscardsDeferredValueAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = LoadDictionary();
        var replacement = new object();
        dictionary[PayloadKey] = replacement;
        var value = dictionary[PayloadKey];
        var count = DeferredFixture.Payload.Constructions;

        await Assert.That(ReferenceEquals(value, replacement)).IsTrue();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Removing a deferred entry does not instantiate its discarded value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalBeforeLookupDiscardsDeferredValueAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = LoadDictionary();
        dictionary.Remove(PayloadKey);
        var contains = dictionary.Contains(PayloadKey);
        var entries = dictionary.Count;
        var constructions = DeferredFixture.Payload.Constructions;

        await Assert.That(contains).IsFalse();
        await Assert.That(entries).IsEqualTo(0);
        await Assert.That(constructions).IsEqualTo(0);
    }

    /// <summary>Dictionary enumeration materializes only when an entry value is requested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationDefersConstructionUntilValueAccessAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = LoadDictionary();
        var values = dictionary.Values;
        var afterValues = DeferredFixture.Payload.Constructions;
        var enumerator = dictionary.GetEnumerator();
        var moved = enumerator.MoveNext();
        var key = enumerator.Key;
        var afterKey = DeferredFixture.Payload.Constructions;
        var value = enumerator.Value;
        var afterValue = DeferredFixture.Payload.Constructions;

        await Assert.That(values.Count).IsEqualTo(1);
        await Assert.That(afterValues).IsEqualTo(0);
        await Assert.That(moved).IsTrue();
        await Assert.That(key).IsEqualTo(PayloadKey);
        await Assert.That(afterKey).IsEqualTo(0);
        await Assert.That(value).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(afterValue).IsEqualTo(1);
    }

    /// <summary>Invalid deferred block boundaries and value offsets are rejected before construction.</summary>
    /// <param name="offset">The position of the corrupt protocol field.</param>
    /// <param name="value">The invalid field value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(846, -1)]
    [Arguments(846, int.MaxValue)]
    [Arguments(854, 1)]
    public async Task InvalidDeferredBlockBoundsAreRejectedAsync(int offset, int value)
    {
        DeferredFixture.Payload.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset, sizeof(int)), value);
        await using var stream = new MemoryStream(bytes);
        var dictionary = new DeferredFixture.DictionaryRoot();

        await Assert.That(() => new BamlComponentLoader().Load(dictionary, stream)).Throws<InvalidDataException>();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(0);
    }

    /// <summary>Loads from a stream that is disposed before deferred lookup.</summary>
    /// <param name="shared">Whether the compiled entry is shared.</param>
    /// <param name="existing">An optional dictionary receiving the compiled entries.</param>
    /// <returns>The hydrated dictionary.</returns>
    private static ResourceDictionary LoadDictionary(bool shared = true, ResourceDictionary? existing = null)
    {
        var dictionary = existing ?? new DeferredFixture.DictionaryRoot();
        var bytes = Convert.FromBase64String(Fixture);
        if (!shared)
        {
            // These two bytes are the only differences in the separately SDK-compiled
            // x:Shared="False" fixture: the shared-set flag and source line position.
            bytes[859] = 1;
            bytes[875] = NonsharedSourceLine;
        }

        using var stream = new MemoryStream(bytes);
        new BamlComponentLoader().Load(dictionary, stream);
        return dictionary;
    }
}
