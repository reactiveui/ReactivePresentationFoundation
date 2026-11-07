// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks automatic registration of directly constructed dictionary reader roots.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The registration call expected in generated source.</summary>
    private const string DictionaryRegisterCall = "XamlDictionaryEntryRegistry.Register";

    /// <summary>The string-key entry registration type.</summary>
    private const string StringEntry = "KeyValuePair<string, int>";

    /// <summary>The long-key entry registration type.</summary>
    private const string LongEntry = "KeyValuePair<long, int>";

    /// <summary>The reader and registry contracts required by the generator.</summary>
    private const string DictionaryEntryContracts = """
        namespace System.Xaml
        {
            public class XamlObjectReaderSettings { }
            public class XamlSchemaContext { }
            public class XamlObjectReader
            {
                public XamlObjectReader(object instance) { }
                public XamlObjectReader(object instance, XamlObjectReaderSettings settings) { }
                public XamlObjectReader(object instance, XamlSchemaContext schemaContext) { }
            }
        }
        namespace RPF
        {
            public static class XamlDictionaryEntryRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Only directly constructed dictionaries with the default schema are discovered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectDictionaryReaderRootsRegisterExactEntries()
    {
        const int expectedCount = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            using Map = System.Collections.Generic.Dictionary<string, int>;
            public sealed class Consumer
            {
                public void Build(XamlSchemaContext schema, XamlObjectReaderSettings settings)
                {
                    _ = new XamlObjectReader(new Map());
                    XamlObjectReader target = new((new Map()));
                    _ = new XamlObjectReader(settings: settings, instance: new Dictionary<string, int>());
                    _ = new XamlObjectReader(new Dictionary<int, string>(), schema);
                    var indirect = new Dictionary<long, string>();
                    indirect = new Dictionary<long, string>();
                    _ = new XamlObjectReader(indirect);
                    _ = new Dictionary<byte, string>();
                }
            }
            """,
            contractSource: DictionaryEntryContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlDictionaryEntryRegistry.Register(typeof(global::System.Collections.Generic.KeyValuePair<string, int>))").Length).IsEqualTo(expectedCount);
        await Assert.That(result.Source.Contains("KeyValuePair<int, string>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<long, string>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<byte, string>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("!global::RPF.XamlDictionaryEntryRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Mutable roots, explicit conversions, subclasses and lookalike readers are not inferred.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonExactReaderRootsAreNotRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public sealed class DerivedMap : Dictionary<int, string> { }
            public sealed class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var local = new Dictionary<long, string>();
                    local = new Dictionary<long, string>();
                    _ = new XamlObjectReader(local);
                    _ = new XamlObjectReader((object)new Dictionary<byte, string>());
                    _ = new XamlObjectReader(new DerivedMap());
                    _ = new XamlObjectReader(new Dictionary<short, string>(), schema);
                    _ = new Fake.Reader(new Dictionary<char, string>());
                }
            }
            namespace Fake { public sealed class Reader { public Reader(object instance) { } } }
            """,
            contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(DictionaryRegisterCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Stable dictionary aliases are registered while replaceable or escaping roots are not.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableDictionaryReaderLocalsRegisterExactEntries()
    {
        var result = Generate(
            """
            using System;
            using System.Collections.Generic;
            using System.Xaml;
            public class Consumer
            {
                static void Touch(ref Dictionary<char, int> value) { }
                public void Build()
                {
                    var stable = new Dictionary<string, int>();
                    var alias = stable;
                    _ = new XamlObjectReader(alias);
                    var mutable = new Dictionary<long, int>();
                    _ = new XamlObjectReader(mutable);
                    mutable = new Dictionary<long, int>();
                    var captured = new Dictionary<byte, int>();
                    _ = new XamlObjectReader(captured);
                    Action callback = () => Console.WriteLine(captured);
                    var escaped = new Dictionary<char, int>();
                    _ = new XamlObjectReader(escaped);
                    Touch(ref escaped);
                }
            }
            """, contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(LongEntry, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<byte, int>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<char, int>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Discovers property-initialized dictionaries inside a directly constructed reader root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionaryInitializersRegisterEntries()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Outer { public Inner Child { get; set; } = null!; }
            public class Inner { public object Map { get; set; } = null!; }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlObjectReader(new Outer { Child = new Inner { Map = ((new Dictionary<string, int>())) } });
                    _ = new XamlObjectReader(new Outer { Child = new Inner { Map = new Dictionary<long, int>() } }, schema);
                    _ = new Outer { Child = new Inner { Map = new Dictionary<byte, int>() } };
                }
            }
            """, contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(LongEntry, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<byte, int>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Nested entries in stable local roots are discovered without following mutable roots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionaryInStableReaderLocalIsRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Root { public object Map { get; set; } = null!; }
            public class Consumer
            {
                static void Touch(ref Root value) { }
                public void Build()
                {
                    var stable = new Root { Map = new Dictionary<string, int>() };
                    var alias = stable;
                    _ = new XamlObjectReader(alias);
                    var mutable = new Root { Map = new Dictionary<long, int>() };
                    _ = new XamlObjectReader(mutable);
                    mutable = new Root();
                    var escaped = new Root { Map = new Dictionary<char, int>() };
                    _ = new XamlObjectReader(escaped);
                    Touch(ref escaped);
                }
            }
            """, contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(LongEntry, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("KeyValuePair<char, int>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Collection initializer entries participate in supported reader roots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryInCollectionInitializerIsRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlObjectReader(new List<object> { new Dictionary<string, int>() });
                    var local = new List<object> { new Dictionary<short, int>() };
                    _ = new XamlObjectReader(local);
                    _ = new XamlObjectReader(new List<object> { new Dictionary<long, int>() }, schema);
                }
            }
            """, contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("KeyValuePair<short, int>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(LongEntry, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Recognizes dictionaries added to an existing collection member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryInExistingCollectionMemberIsRegistered()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Root { public List<object> Items { get; } = new(); }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlObjectReader(new Root { Items = { new Dictionary<string, int>() } });
                    var root = new Root { Items = { new Dictionary<short, int>() } };
                    _ = new XamlObjectReader(root);
                    _ = new XamlObjectReader(new Root { Items = { new Dictionary<long, int>() } }, schema);
                }
            }
            """, contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(StringEntry, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("KeyValuePair<short, int>", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(LongEntry, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Inaccessible generic arguments request explicit registration instead of emitting invalid source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InaccessibleDictionaryEntryRequestsExplicitRegistration()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public sealed class Consumer
            {
                private sealed class PrivateKey { }
                public object Build() => new XamlObjectReader(new Dictionary<PrivateKey, int>());
            }
            """,
            contractSource: DictionaryEntryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
        await Assert.That(result.Source.Contains(DictionaryRegisterCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Incompatible registry or reader signatures do not emit registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryDiscoveryRequiresMatchingContracts()
    {
        const string source = "public class Consumer { public object Build() => new System.Xaml.XamlObjectReader(new System.Collections.Generic.Dictionary<string, int>()); }";
        var wrongReturn = DictionaryEntryContracts.Replace("public static void Register(System.Type type) { }", "public static int Register(System.Type type) => 0;", StringComparison.Ordinal);
        var noSwitch = DictionaryEntryContracts.Replace("public static bool ReflectionFallbackEnabled => false;", "public static int ReflectionFallbackEnabled => 0;", StringComparison.Ordinal);
        var wrongReader = DictionaryEntryContracts.Replace("XamlObjectReader(object instance)", "XamlObjectReader(System.Collections.IDictionary instance)", StringComparison.Ordinal);
        foreach (var contract in new[] { wrongReturn, noSwitch, wrongReader })
        {
            var result = Generate(source, contractSource: contract);
            await Assert.That(result.Errors).IsEqualTo(string.Empty);
            await Assert.That(result.Source.Contains(DictionaryRegisterCall, StringComparison.Ordinal)).IsFalse();
        }
    }
}
