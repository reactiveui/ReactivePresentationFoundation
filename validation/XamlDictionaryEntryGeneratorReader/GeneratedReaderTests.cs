// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using RPF;

namespace RPF.XamlDictionaryEntryGeneratorReader.Tests;

/// <summary>Checks generated registration with the real XAML object reader.</summary>
public sealed class GeneratedReaderTests
{
    /// <summary>A direct dictionary root is registered before the reader traverses it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectDictionaryRootUsesGeneratedRegistration()
    {
        const int expectedValue = 7;
        using var reader = new XamlObjectReader(new Dictionary<string, int> { ["key"] = expectedValue });
        var lookup = typeof(XamlDictionaryEntryRegistry).GetMethod("GetProperty", BindingFlags.Static | BindingFlags.NonPublic)!;
        var property = (PropertyInfo?)lookup.Invoke(null, [typeof(KeyValuePair<string, int>), "Key"]);
        var key = false;
        var value = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.Value)
            {
                key |= Equals(reader.Value, "key");
                value |= Equals(reader.Value, "7");
            }
        }

        await Assert.That(XamlDictionaryEntryRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(property?.Name).IsEqualTo("Key");
        await Assert.That(key).IsTrue();
        await Assert.That(value).IsTrue();
    }

    /// <summary>A real reader recognizes an entry registered from a stable dictionary local.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableLocalDictionaryRootUsesGeneratedRegistration()
    {
        var map = new Dictionary<int, string> { [1] = "local-value" };
        await Assert.That(map.Count).IsEqualTo(1);
        using var reader = new XamlObjectReader(map);
        var found = false;
        while (reader.Read())
        {
            found |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "local-value");
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>A real reader uses generated entry metadata for a nested initialized dictionary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionaryUsesGeneratedRegistration()
    {
        using var reader = new XamlObjectReader(new Holder { Map = new Dictionary<short, string> { [1] = "nested-value" } });
        var found = false;
        while (reader.Read())
        {
            found |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "nested-value");
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>A reader root containing a dictionary.</summary>
    public sealed class Holder
    {
        /// <summary>Gets or sets the nested dictionary.</summary>
        public object Map { get; set; } = new();
    }
}
