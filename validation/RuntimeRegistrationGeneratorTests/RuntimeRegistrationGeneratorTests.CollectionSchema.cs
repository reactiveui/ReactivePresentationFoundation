// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks generated collection schema registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The paired reader and registry contracts.</summary>
    private const string CollectionSchemaContracts = """
        namespace System.Xaml
        {
            public class XamlObjectReaderSettings { }
            public class XamlSchemaContext { }
            public class XamlObjectReader
            {
                public XamlObjectReader(object instance) { }
                public XamlObjectReader(object instance, XamlSchemaContext schema) { }
            }
        }
        namespace RPF
        {
            public static class XamlCollectionSchemaRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Registers ordinary types and closed collection contracts for supported owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderOwnersRegisterCollectionSchemaTypes()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Item { }
            public class Owner { public Item Value { get; } = new(); public List<Item> Items { get; } = new();
                public IDictionary<string, Item> Map { get; } = new Dictionary<string, Item>(); }
            public class Consumer { public object Build() => new XamlObjectReader(new Owner()); }
            """, contractSource: CollectionSchemaContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlCollectionSchemaRegistry.Register(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionSchemaRegistry.Register(typeof(global::Item))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(
            "XamlCollectionSchemaRegistry.Register(typeof(global::System.Collections.Generic.ICollection<global::Item>))",
            StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(
            "XamlCollectionSchemaRegistry.Register(typeof(global::System.Collections.Generic.IDictionary<string, global::Item>))",
            StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("!global::RPF.XamlCollectionSchemaRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Does not infer a root with a custom schema.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomSchemaDoesNotGenerateCollectionSchemaRegistrations()
    {
        var result = Generate(
            """
            using System.Xaml;
            public class Owner { }
            public class Consumer { public object Build(XamlSchemaContext schema) => new XamlObjectReader(new Owner(), schema); }
            """, contractSource: CollectionSchemaContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlCollectionSchemaRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }
}
