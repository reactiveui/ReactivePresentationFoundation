// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks generated XAML collection-method registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The reader and registry contracts required by this discovery path.</summary>
    private const string CollectionMethodContracts = """
        namespace System.Xaml
        {
            public class XamlObjectReaderSettings { }
            public class XamlSchemaContext { }
            public class XamlObjectReader
            {
                public XamlObjectReader(object instance) { }
                public XamlObjectReader(object instance, XamlObjectReaderSettings settings) { }
                public XamlObjectReader(object instance, XamlSchemaContext schema) { }
            }
        }
        namespace RPF
        {
            public static class XamlCollectionMethodRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Finds read-only custom collection declarations on root and nested owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderOwnersRegisterReadOnlyCollectionTypes()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Xaml;
            public class Custom : IEnumerable<string> { public void Add(string value) { } public IEnumerator<string> GetEnumerator() => null!;
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
            public class Other : IEnumerable<int> { public void Add(int value) { } public IEnumerator<int> GetEnumerator() => null!;
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
            public class Parent { public Custom Items { get; } = new(); public List<string> List { get; } = new(); }
            public class Child : Parent { public Other NestedItems { get; } = new(); public Other Writable { get; set; } = new(); }
            public class Outer { public Child Child { get; set; } = new(); }
            public class Consumer
            {
                public void Build()
                {
                    var root = new Outer { Child = new Child() };
                    _ = new XamlObjectReader(root);
                }
            }
            """, contractSource: CollectionMethodContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(global::Custom))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(global::Other))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(global::System.Collections.Generic.List<string>))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("!global::RPF.XamlCollectionMethodRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Does not infer mutable roots, custom schemas or types used only by writable properties.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedCollectionOwnersRemainExplicit()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Xaml;
            public class Custom : IEnumerable<string> { public void Add(string value) { } public IEnumerator<string> GetEnumerator() => null!;
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
            public class Root { public Custom Items { get; } = new(); }
            public class WritableRoot { public Custom Items { get; set; } = new(); }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var local = new Root();
                    _ = new XamlObjectReader(local);
                    local = new Root();
                    _ = new XamlObjectReader(new Root(), schema);
                    _ = new XamlObjectReader(new WritableRoot());
                }
            }
            """, contractSource: CollectionMethodContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Inaccessible collection declarations request explicit registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InaccessibleCollectionRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Xaml;
            public class Consumer
            {
                private sealed class Custom : IEnumerable<string> { public void Add(string value) { } public IEnumerator<string> GetEnumerator() => null!;
                    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
                private sealed class Root { public Custom Items { get; } = new(); }
                public object Build() => new XamlObjectReader(new Root());
            }
            """, contractSource: CollectionMethodContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Handles the enumerator pattern without rooting ordinary enumerable values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MethodBasedCollectionIsRegisteredWithoutString()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Xaml;
            public class Pattern { public IEnumerator GetEnumerator() => null!; public void Add(int value) { } }
            public class Root { public Pattern Items { get; } = new(); public ICollection<int> Generic { get; } = new List<int>(); public string Text { get; } = ""; }
            public class Consumer { public object Build() => new XamlObjectReader(new Root()); }
            """, contractSource: CollectionMethodContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(global::Pattern))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(global::System.Collections.Generic.ICollection<int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlCollectionMethodRegistry.Register(typeof(string))", StringComparison.Ordinal)).IsFalse();
    }
}
