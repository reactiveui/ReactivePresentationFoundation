// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.XamlDictionaryEntryAot.Tests;

/// <summary>Checks registered dictionary-entry property lookup with reflection fallback disabled.</summary>
public sealed class XamlDictionaryEntryTests
{
    /// <summary>The test value stored in the generic entry.</summary>
    private const int TestValue = 42;

    /// <summary>Closed generic and inherited properties remain discoverable and readable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredPropertiesAreAvailable()
    {
        await Assert.That(XamlDictionaryEntryRegistry.ReflectionFallbackEnabled).IsFalse();
        XamlDictionaryEntryRegistry.Register(typeof(KeyValuePair<string, int>));
        XamlDictionaryEntryRegistry.Register(typeof(DerivedEntry));
        var entry = new KeyValuePair<string, int>("key", TestValue);
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), "Key")!.GetValue(entry)).IsEqualTo("key");
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), "Value")!.GetValue(entry)).IsEqualTo(TestValue);
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(typeof(DerivedEntry), "Key")!.GetValue(new DerivedEntry())).IsEqualTo("base");
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(typeof(DerivedEntry), "Missing")).IsNull();
    }

    /// <summary>An unregistered type fails when registered-only fallback is reached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredFallbackFailsClearly()
    {
        await Assert.That(static () => XamlDictionaryEntryRegistry.GetProperty(typeof(UnregisteredEntry), "Key")).Throws<InvalidOperationException>();
        await Assert.That(static () => XamlDictionaryEntryRegistry.GetProperty(null!, "Key")).Throws<NullReferenceException>();
    }

    /// <summary>A base entry with a readable key.</summary>
    public class BaseEntry
    {
        /// <summary>Gets the base key.</summary>
        public string Key => "base";
    }

    /// <summary>An entry inheriting its key.</summary>
    public sealed class DerivedEntry : BaseEntry;

    /// <summary>An entry deliberately omitted from registration.</summary>
    public sealed class UnregisteredEntry
    {
        /// <summary>Gets a key that is deliberately not registered.</summary>
        public string Key => "unregistered";
    }
}
