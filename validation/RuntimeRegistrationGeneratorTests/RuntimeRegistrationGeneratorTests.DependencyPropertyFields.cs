// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks generated dependency-property field owner registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The generated registry call.</summary>
    private const string FieldOwnerRegistrationCall = "XamlDependencyPropertyFieldRegistry.Register";

    /// <summary>The paired schema and registry contracts.</summary>
    private const string FieldOwnerContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlObjectWriterSettings { public object RootObjectInstance { get; set; } }
            public class XamlSchemaContext
            {
                public virtual XamlType GetXamlType(System.Type type) => new();
                public XamlType GetXamlType(object type) => new();
            }
        }
        namespace RPF
        {
            public static class XamlDependencyPropertyFieldRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Direct framework lookups generate guarded exact registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaLookupsRegisterFieldOwners()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Xaml;
            public class Owner { }
            public class Nested<T> { }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = schema.GetXamlType(typeof(Owner));
                    _ = schema.GetXamlType((System.Type)typeof(Owner));
                    _ = schema.GetXamlType(typeof(Nested<int>));
                }
            }
            """, contractSource: FieldOwnerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlDependencyPropertyFieldRegistry.Register(typeof(global::Owner))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("XamlDependencyPropertyFieldRegistry.Register(typeof(global::Nested<int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("!global::RPF.XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Indirect values, unrelated overloads and lookalikes do not produce registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndirectAndUnrelatedLookupsDoNotRegisterFieldOwners()
    {
        var result = Generate(
            """
            using System;
            using System.Xaml;
            public class Owner { }
            public class Decoy { public object GetXamlType(Type type) => null; }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    Type indirect = typeof(Owner);
                    _ = schema.GetXamlType(indirect);
                    _ = schema.GetXamlType((object)typeof(Owner));
                    _ = new Decoy().GetXamlType(typeof(Owner));
                }
            }
            """, contractSource: FieldOwnerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(FieldOwnerRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Incompatible registry contracts do not produce broken registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncompatibleFieldRegistryIsIgnored()
    {
        const string source = "public class Owner { } public class Consumer { public object Build(System.Xaml.XamlSchemaContext schema) => schema.GetXamlType(typeof(Owner)); }";
        var contract = FieldOwnerContracts.Replace("public static void Register(System.Type type)", "public static void Register(int type)", StringComparison.Ordinal);
        var result = Generate(source, contractSource: contract);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(FieldOwnerRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A consumer shadow cannot redirect generated registry calls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShadowedFieldRegistryRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF
            {
                public static class XamlDependencyPropertyFieldRegistry
                {
                    public static bool ReflectionFallbackEnabled => false;
                    public static void Register(System.Type type) { }
                }
            }
            public class Owner { }
            public class Consumer { public object Build(System.Xaml.XamlSchemaContext schema) => schema.GetXamlType(typeof(Owner)); }
            """, contractSource: FieldOwnerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(FieldOwnerRegistrationCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Discovers direct and stable-local writer roots but ignores replaceable values and decoys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterSettingsRegisterConstructedRoots()
    {
        var result = Generate(
            """
            using System.Xaml;
            public class Direct { }
            public class Stable { }
            public class Replaced { }
            public class DecoyValue { }
            public class Decoy { public object RootObjectInstance { get; set; } }
            public class Consumer
            {
                public void Build()
                {
                    var settings = new XamlObjectWriterSettings { RootObjectInstance = new Direct() };
                    var stable = new Stable();
                    settings.RootObjectInstance = stable;
                    var replaced = new Replaced();
                    replaced = new Replaced();
                    settings.RootObjectInstance = replaced;
                    _ = new Decoy { RootObjectInstance = new DecoyValue() };
                }
            }
            """, contractSource: FieldOwnerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlDependencyPropertyFieldRegistry.Register(typeof(global::Direct))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlDependencyPropertyFieldRegistry.Register(typeof(global::Stable))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlDependencyPropertyFieldRegistry.Register(typeof(global::Replaced))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlDependencyPropertyFieldRegistry.Register(typeof(global::DecoyValue))", StringComparison.Ordinal)).IsFalse();
    }
}
