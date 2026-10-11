// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml.Tests;

/// <summary>Checks recursive lookup of a nonshared compiled resource.</summary>
public sealed partial class DeferredResourceParityTests
{
    /// <summary>The key used by the recursive fixture.</summary>
    private const string RecursiveKey = "recursive";

    /// <summary>Microsoft WPF SDK output for recursive, failing, and ordinary entries.</summary>
    private const string RecursionFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdJQAAAAAfRGVmZXJyZWRGaXh0dXJlLlRocm93aW5nUGF5bG9hZCALAAAHcGF5bG9hZB0mAQAAACBEZWZlcnJlZEZpeHR1cmUuUmVjdXJzaXZlUGF5bG9hZCANAQAJcmVjdXJzaXZlHSICAAAAHERlZmVycmVkRml4dHVyZS5PdGhlclBheWxvYWQgCQIABW90aGVyA/T9ADYVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADZXAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADaOAAAAJUsAAAAmCQAAAAAAAAABJgkBAA8AAAAAASYJAgAeAAAAAAADAAAANrsAAAAENuEAAAADAQAANvQAAAAENh0BAAADAgAANjABAAAENkMBAAAENlQBAAAC";

    /// <summary>Microsoft WPF SDK output for a shared inheritance-context probe.</summary>
    private const string ContextFixture =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQQAAPU5hdGl2ZSwgVmVyc2lvbj0xLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPW51bGwbMR1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQ9EZWZlcnJlZEZpeHR1cmUAADUBAAAAjgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdIgAAAAAcRGVmZXJyZWRGaXh0dXJlLkNvbnRleHRQcm9iZSALAAAHcGF5bG9hZAP0/QA2FQAAABRGADlodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbC9wcmVzZW50YXRpb24EAAEAAgADAAQAFDoBeCxodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dpbmZ4LzIwMDYveGFtbAQAAQACAAUABAA2VwAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2jgAAACUZAAAAJgkAAAAAAAAAAAMAAAA2uwAAAAQ2zgAAAAQ24QAAAAI=";

    /// <summary>An active resource is unavailable to its own recursive lookup but can be requested again later.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveNonsharedLookupIsUnavailableUntilConstructionCompletesAsync()
    {
        DeferredFixture.RecursivePayload.Attempts = 0;
        DeferredFixture.RecursivePayload.NestedContains = true;
        DeferredFixture.RecursivePayload.NestedValue = new();
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using (var stream = new MemoryStream(Convert.FromBase64String(RecursionFixture)))
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }

        DeferredFixture.RecursivePayload.SetDictionary(dictionary);
        try
        {
            var first = dictionary[RecursiveKey];
            var containsDuring = DeferredFixture.RecursivePayload.NestedContains;
            var nested = DeferredFixture.RecursivePayload.NestedValue;
            var attemptsAfterFirst = DeferredFixture.RecursivePayload.Attempts;
            var second = dictionary[RecursiveKey];
            var attemptsAfterSecond = DeferredFixture.RecursivePayload.Attempts;

            await Assert.That(first).IsTypeOf<DeferredFixture.RecursivePayload>();
            await Assert.That(containsDuring).IsFalse();
            await Assert.That(nested).IsNull();
            await Assert.That(attemptsAfterFirst).IsEqualTo(1);
            await Assert.That(second).IsTypeOf<DeferredFixture.RecursivePayload>();
            await Assert.That(ReferenceEquals(first, second)).IsFalse();
            await Assert.That(attemptsAfterSecond).IsEqualTo(Two);
            await Assert.That(dictionary.Contains(RecursiveKey)).IsTrue();
        }
        finally
        {
            DeferredFixture.RecursivePayload.SetDictionary(null);
        }
    }

    /// <summary>A shared entry is visible to reentrant lookup during inheritance-context preparation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextPreparationReentryConstructsAgainAndOuterValueWinsAsync()
    {
        var dictionary = LoadContextDictionary();
        var owner = new System.Windows.FrameworkElement { Resources = dictionary };
        DeferredFixture.ContextProbe.Reenter = true;
        try
        {
            var outer = dictionary[PayloadKey];
            var cached = dictionary[PayloadKey];
            var nested = DeferredFixture.ContextProbe.Nested;

            await Assert.That(DeferredFixture.ContextProbe.ContainsAtCallback).IsTrue();
            await Assert.That(nested).IsTypeOf<DeferredFixture.ContextProbe>();
            await Assert.That(ReferenceEquals(nested, outer)).IsFalse();
            await Assert.That(ReferenceEquals(cached, outer)).IsTrue();
            await Assert.That(DeferredFixture.ContextProbe.Attempts).IsEqualTo(Two);
            await Assert.That(DeferredFixture.ContextProbe.Events).IsEqualTo(Two);
            await Assert.That(dictionary.Contains(PayloadKey)).IsTrue();
            await Assert.That(ReferenceEquals(GetContext(outer), owner)).IsTrue();
            await Assert.That(ReferenceEquals(GetContext(nested!), owner)).IsTrue();
        }
        finally
        {
            DeferredFixture.ContextProbe.Reenter = false;
            DeferredFixture.ContextProbe.SetDictionary(null);
            DeferredFixture.ContextProbe.FirstCallback = null;
            DeferredFixture.ContextProbe.Nested = null;
            GC.KeepAlive(owner);
        }
    }

    /// <summary>A context preparation failure does not permanently mark a successfully constructed entry as failed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextPreparationFailureAllowsLaterConstructionAsync()
    {
        var dictionary = LoadContextDictionary();
        var owner = new System.Windows.FrameworkElement { Resources = dictionary };
        DeferredFixture.ContextProbe.Throw = true;
        try
        {
            await Assert.That(() => dictionary[PayloadKey]).Throws<InvalidOperationException>();
            var afterFailure = DeferredFixture.ContextProbe.Attempts;
            var contains = dictionary.Contains(PayloadKey);
            DeferredFixture.ContextProbe.Throw = false;
            var value = dictionary[PayloadKey];

            await Assert.That(afterFailure).IsEqualTo(1);
            await Assert.That(DeferredFixture.ContextProbe.ContainsAtCallback).IsTrue();
            await Assert.That(contains).IsTrue();
            await Assert.That(value).IsTypeOf<DeferredFixture.ContextProbe>();
            await Assert.That(DeferredFixture.ContextProbe.Attempts).IsEqualTo(Two);
        }
        finally
        {
            DeferredFixture.ContextProbe.Throw = false;
            DeferredFixture.ContextProbe.SetDictionary(null);
            DeferredFixture.ContextProbe.FirstCallback = null;
            DeferredFixture.ContextProbe.Nested = null;
            GC.KeepAlive(owner);
        }
    }

    /// <summary>A nested successful lookup remains cached when outer context preparation fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPreparationSurvivesOuterPreparationFailureAsync()
    {
        var dictionary = LoadContextDictionary();
        var owner = new System.Windows.FrameworkElement { Resources = dictionary };
        DeferredFixture.ContextProbe.Reenter = true;
        DeferredFixture.ContextProbe.Throw = true;
        try
        {
            await Assert.That(() => dictionary[PayloadKey]).Throws<InvalidOperationException>();
            var nested = DeferredFixture.ContextProbe.Nested;
            var contains = dictionary.Contains(PayloadKey);
            var attempts = DeferredFixture.ContextProbe.Attempts;
            DeferredFixture.ContextProbe.Throw = false;
            var cached = dictionary[PayloadKey];

            await Assert.That(nested).IsTypeOf<DeferredFixture.ContextProbe>();
            await Assert.That(contains).IsTrue();
            await Assert.That(attempts).IsEqualTo(Two);
            await Assert.That(ReferenceEquals(cached, nested)).IsTrue();
            await Assert.That(DeferredFixture.ContextProbe.Attempts).IsEqualTo(Two);
            await Assert.That(ReferenceEquals(GetContext(DeferredFixture.ContextProbe.FirstCallback!), owner)).IsTrue();
            await Assert.That(ReferenceEquals(GetContext(nested!), owner)).IsTrue();
        }
        finally
        {
            DeferredFixture.ContextProbe.Reenter = false;
            DeferredFixture.ContextProbe.Throw = false;
            DeferredFixture.ContextProbe.SetDictionary(null);
            DeferredFixture.ContextProbe.FirstCallback = null;
            DeferredFixture.ContextProbe.Nested = null;
            GC.KeepAlive(owner);
        }
    }

    /// <summary>Loads and initializes the native compiled context callback fixture.</summary>
    /// <returns>The dictionary retaining the deferred entry.</returns>
    private static DeferredFixture.DictionaryRoot LoadContextDictionary()
    {
        DeferredFixture.ContextProbe.Attempts = 0;
        DeferredFixture.ContextProbe.Events = 0;
        DeferredFixture.ContextProbe.ContainsAtCallback = null;
        DeferredFixture.ContextProbe.Nested = null;
        DeferredFixture.ContextProbe.FirstCallback = null;
        DeferredFixture.ContextProbe.Reenter = false;
        DeferredFixture.ContextProbe.Throw = false;
        var dictionary = new DeferredFixture.DictionaryRoot();
        using var stream = new MemoryStream(Convert.FromBase64String(ContextFixture));
        new BamlComponentLoader().Load(dictionary, stream);
        DeferredFixture.ContextProbe.SetDictionary(dictionary);
        return dictionary;
    }

    /// <summary>Reads the context retained by a constructed resource.</summary>
    /// <param name="value">The resource value.</param>
    /// <returns>The current inheritance owner.</returns>
    private static object? GetContext(object value) => typeof(System.Windows.DependencyObject)
        .GetProperty("InheritanceContext", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value);
}
