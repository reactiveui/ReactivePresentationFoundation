// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks generated schema member metadata registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The emitted registration call prefix.</summary>
    private const string SchemaMemberRegistrationCall = "XamlSchemaMemberRegistry.Register";

    /// <summary>The paired schema, reader, writer and registry contracts.</summary>
    private const string SchemaMemberContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlSchemaContext { public virtual XamlType GetXamlType(System.Type type) => new(); }
            public class XamlObjectReaderSettings { }
            public class XamlObjectReader
            {
                public XamlObjectReader(object instance) { }
                public XamlObjectReader(object instance, XamlSchemaContext schema) { }
            }
            public class XamlObjectWriterSettings { public object RootObjectInstance { get; set; } }
        }
        namespace RPF
        {
            public static class XamlSchemaMemberRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Discovers exact roots and nested owners across the supported entry points.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaMembersRegisterKnownTypes()
    {
        var result = Generate(
            """
            using System.Xaml;
            public class Root { public Child Value { get; set; } }
            public class Child { }
            public class SchemaType { }
            public class WriterRoot { }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var root = new Root { Value = new Child() };
                    _ = new XamlObjectReader(root);
                    _ = schema.GetXamlType(typeof(SchemaType));
                    _ = new XamlObjectWriterSettings { RootObjectInstance = new WriterRoot() };
                }
            }
            """, contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "Root", "Child", "SchemaType", "WriterRoot" })
        {
            await Assert.That(result.Source.Contains($"XamlSchemaMemberRegistry.Register(typeof(global::{name}))", StringComparison.Ordinal)).IsTrue();
        }

        await Assert.That(result.Source.Contains("!global::RPF.XamlSchemaMemberRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Custom-schema readers and replaceable roots remain explicit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaMembersDoNotInferUnsupportedReaderRoots()
    {
        var result = Generate(
            """
            using System.Xaml;
            public class Root { }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    var root = new Root();
                    root = new Root();
                    _ = new XamlObjectReader(root);
                    _ = new XamlObjectReader(new Root(), schema);
                }
            }
            """, contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaMemberRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A shadowed registry name cannot redirect generated registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaMemberRegistryShadowRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF
            {
                public static class XamlSchemaMemberRegistry
                {
                    public static bool ReflectionFallbackEnabled => false;
                    public static void Register(System.Type type) { }
                }
            }
            public class Root { }
            public class Consumer { public object Build() => new System.Xaml.XamlObjectReader(new Root()); }
            """, contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaMemberRegistrationCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }
}
