// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks generated XAML serialization-method registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The expected registration API name.</summary>
    private const string ShouldSerializeRegistration = "XamlShouldSerializeRegistry.Register";

    /// <summary>The generated child registration.</summary>
    private const string ChildRegistration = "XamlShouldSerializeRegistry.Register(typeof(global::Child))";

    /// <summary>The generated other-type registration.</summary>
    private const string OtherRegistration = "XamlShouldSerializeRegistry.Register(typeof(global::Other))";

    /// <summary>The reader and registration contracts used in these tests.</summary>
    private const string ShouldSerializeContracts = """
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
            public static class XamlShouldSerializeRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Registers root and inherited member declaring types only once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectReaderRootsRegisterMemberDeclaringTypes()
    {
        const int expectedCount = 2;
        var result = Generate(
            """
            using System.Xaml;
            public class Parent<T> { public T Value { get; set; } = default!; }
            public sealed class Child : Parent<int> { public int Count { get; set; } }
            public class Consumer
            {
                public void Build(XamlObjectReaderSettings settings)
                {
                    _ = new XamlObjectReader(new Child());
                    _ = new XamlObjectReader(settings: settings, instance: new Child());
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split(ChildRegistration).Length).IsEqualTo(expectedCount);
        await Assert.That(result.Source.Split("XamlShouldSerializeRegistry.Register(typeof(global::Parent<int>))").Length).IsEqualTo(expectedCount);
        await Assert.That(result.Source.Contains("!global::RPF.XamlShouldSerializeRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Does not infer mutable roots, explicit conversions, or custom schemas.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownReaderRootsRemainExplicit()
    {
        var result = Generate(
            """
            using System.Xaml;
            public class Value { public int Number { get; set; } }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var local = new Value();
                    local = new Value();
                    _ = new XamlObjectReader(local);
                    _ = new XamlObjectReader((object)new Value());
                    _ = new XamlObjectReader(new Value(), schema);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ShouldSerializeRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Follows stable local aliases but rejects later writes, capture and reference escape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableReaderLocalsAreRegistered()
    {
        var result = Generate(
            """
            using System;
            using System.Xaml;
            public class Stable { public int Value { get; set; } }
            public class Mutable { public int Value { get; set; } }
            public class Captured { public int Value { get; set; } }
            public class Escaped { public int Value { get; set; } }
            public class Consumer
            {
                static void Touch(ref Escaped value) { }
                public void Build()
                {
                    var stable = new Stable();
                    var alias = stable;
                    _ = new XamlObjectReader(alias);
                    var mutable = new Mutable();
                    _ = new XamlObjectReader(mutable);
                    mutable = new Mutable();
                    var captured = new Captured();
                    _ = new XamlObjectReader(captured);
                    Action callback = () => Console.WriteLine(captured);
                    var escaped = new Escaped();
                    _ = new XamlObjectReader(escaped);
                    Touch(ref escaped);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::Stable))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::Mutable))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::Captured))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::Escaped))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Registers directly initialized nested owners and their dictionary entries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedReaderOwnersAreRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Parent { public object Child { get; set; } = null!; }
            public class Child { public object Map { get; set; } = null!; }
            public class Other { public int Value { get; set; } }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlObjectReader(new Parent { Child = new Child { Map = new Dictionary<string, int>() } });
                    _ = new XamlObjectReader(new Parent { Child = new Other() }, schema);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::System.Collections.Generic.Dictionary<string, int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlShouldSerializeRegistry.Register(typeof(global::System.Collections.Generic.KeyValuePair<string, int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(OtherRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Nested owner registrations follow a stable local root but not a captured root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedStableReaderLocalsAreRegistered()
    {
        var result = Generate(
            """
            using System;
            using System.Xaml;
            public class Root { public object Child { get; set; } = null!; }
            public class Child { public int Value { get; set; } }
            public class Other { public int Value { get; set; } }
            public class Consumer
            {
                public void Build()
                {
                    var stable = new Root { Child = new Child() };
                    var alias = stable;
                    _ = new XamlObjectReader(alias);
                    var captured = new Root { Child = new Other() };
                    _ = new XamlObjectReader(captured);
                    Action callback = () => Console.WriteLine(captured);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(OtherRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Discovers object types passed to collection initializer add operations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionInitializerOwnersAreRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Child { public int Value { get; set; } }
            public class Other { public int Value { get; set; } }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var local = new List<object> { new Child() };
                    _ = new XamlObjectReader(local);
                    _ = new XamlObjectReader(new List<object> { new Other() }, schema);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(OtherRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Recognizes owners added through an existing collection member initializer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingCollectionMemberOwnersAreRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Root { public List<object> Items { get; } = new(); }
            public class Child { public int Value { get; set; } }
            public class Other { public int Value { get; set; } }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var local = new Root { Items = { new Child() } };
                    _ = new XamlObjectReader(local);
                    _ = new XamlObjectReader(new Root { Items = { new Other() } }, schema);
                }
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(OtherRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Recognizes target-typed constructions in an existing typed collection member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedCollectionMemberEntriesAreRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Root { public List<Child> Items { get; } = new(); }
            public class Child { public int Value { get; set; } }
            public class Consumer { public object Build() => new XamlObjectReader(new Root { Items = { new() } }); }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>User-defined element conversions are not treated as identity-preserving.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UserConvertedCollectionElementsAreNotRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Child { public int Value { get; set; } }
            public class Wrapper { public static implicit operator Wrapper(Child value) => new(); }
            public class Consumer { public object Build() => new XamlObjectReader(new List<Wrapper> { new Child() }); }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(ChildRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Inaccessible roots request explicit registration from an accessible scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InaccessibleReaderRootRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class Consumer
            {
                private sealed class Hidden { public int Value { get; set; } }
                public object Build() => new System.Xaml.XamlObjectReader(new Hidden());
            }
            """, contractSource: ShouldSerializeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        await Assert.That(result.Source.Contains(ShouldSerializeRegistration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Incompatible reader and registry contracts do not emit registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShouldSerializeDiscoveryRequiresMatchingContracts()
    {
        const string source = "public class Value { public int Number { get; set; } } public class Consumer { public object Build() => new System.Xaml.XamlObjectReader(new Value()); }";
        var wrongReturn = ShouldSerializeContracts.Replace("public static void Register(System.Type type) { }", "public static int Register(System.Type type) => 0;", StringComparison.Ordinal);
        var noSwitch = ShouldSerializeContracts.Replace("public static bool ReflectionFallbackEnabled => false;", "public static int ReflectionFallbackEnabled => 0;", StringComparison.Ordinal);
        foreach (var contract in new[] { wrongReturn, noSwitch })
        {
            var result = Generate(source, contractSource: contract);
            await Assert.That(result.Errors).IsEqualTo(string.Empty);
            await Assert.That(result.Source.Contains(ShouldSerializeRegistration, StringComparison.Ordinal)).IsFalse();
        }
    }
}
