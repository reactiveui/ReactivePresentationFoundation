// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using RPF;

namespace RPF.XamlDictionaryEntryGeneratorAot.Tests;

/// <summary>Checks generated dictionary-entry registration with reflection fallback disabled.</summary>
public sealed class GeneratedDictionaryEntryTests
{
    /// <summary>The value property name on dictionary entries.</summary>
    private const string ValueProperty = "Value";

    /// <summary>A direct dictionary root preserves its exact entry properties automatically.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectRootRegistersEntry()
    {
        _ = new XamlObjectReader(new Dictionary<string, int>());
        var entry = new KeyValuePair<string, int>("key", 1);
        await Assert.That(XamlDictionaryEntryRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), "Key")!.GetValue(entry)).IsEqualTo("key");
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), ValueProperty)!.GetValue(entry)).IsEqualTo(1);
    }

    /// <summary>An indirectly supplied dictionary still needs explicit registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndirectRootRemainsUnregistered()
    {
        _ = new XamlObjectReader(CreateMap());
        await Assert.That(static () => XamlDictionaryEntryRegistry.GetProperty(typeof(KeyValuePair<long, int>), "Key")).Throws<InvalidOperationException>();
    }

    /// <summary>A stable local alias preserves the exact dictionary-entry metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableLocalRootRegistersEntry()
    {
        var map = new Dictionary<int, string>();
        var alias = map;
        await Assert.That(map.Count).IsEqualTo(0);
        await Assert.That(alias.Count).IsEqualTo(0);
        _ = new XamlObjectReader(alias);
        var entry = new KeyValuePair<int, string>(1, "value");
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), ValueProperty)!.GetValue(entry)).IsEqualTo("value");
    }

    /// <summary>A nested property initializer preserves its dictionary-entry metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionaryRegistersEntry()
    {
        _ = new XamlObjectReader(new Holder { Map = new Dictionary<short, string>() });
        var entry = new KeyValuePair<short, string>(1, "nested");
        await Assert.That(XamlDictionaryEntryRegistry.GetProperty(entry.GetType(), ValueProperty)!.GetValue(entry)).IsEqualTo("nested");
    }

    /// <summary>Supplies a dictionary through a method to keep its entry type undiscovered.</summary>
    /// <returns>The indirect dictionary.</returns>
    private static Dictionary<long, int> CreateMap() => [];

    /// <summary>A reader root containing a dictionary.</summary>
    public sealed class Holder
    {
        /// <summary>Gets or sets the nested dictionary.</summary>
        public object Map { get; set; } = new();
    }
}
