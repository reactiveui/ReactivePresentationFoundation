// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks schema type discovery from XamlType constructors.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Minimal XamlType constructor and schema registry contracts.</summary>
    private const string SchemaConstructorContracts = """
        namespace System.Xaml.Schema
        {
            public class XamlTypeInvoker { }
        }
        namespace System.Xaml
        {
            public class XamlType
            {
                public XamlType(System.Type underlyingType, XamlSchemaContext schemaContext) { }
                public XamlType(System.Type underlyingType, XamlSchemaContext schemaContext, System.Xaml.Schema.XamlTypeInvoker invoker) { }
                public XamlType(object value, XamlSchemaContext schemaContext) { }
            }
            public class XamlSchemaContext
            {
                public virtual XamlType GetXamlType(System.Type type) => new(type, this);
            }
        }
        namespace RPF
        {
            public static class XamlSchemaTypeRegistry
            {
                public static bool DynamicCodeFallbackEnabled => false;
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>Direct constructor arguments and schema lookups register each exact shape once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectXamlTypeConstructorsRegisterExactShapes()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            using System.Xaml.Schema;
            using Descriptor = System.Xaml.XamlType;
            public class ExplicitItem { }
            public class TargetTypedItem { }
            public class NamedItem { }
            public class InitializerItem { }
            public class ThreeArgumentInitializerItem { }
            public class SharedItem { }
            public class CastItem { }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema, XamlTypeInvoker invoker)
                {
                    _ = new Descriptor(typeof(List<ExplicitItem>), schema);
                    _ = new Descriptor((typeof(List<ExplicitItem>)), schema);
                    Descriptor targetTyped = new(typeof(TargetTypedItem[]), schema);
                    _ = new Descriptor(invoker: invoker, schemaContext: schema, underlyingType: typeof(List<NamedItem>));
                    _ = new Descriptor(typeof(List<SharedItem>), schema, invoker);
                    _ = schema.GetXamlType(typeof(List<SharedItem>));
                    _ = new Descriptor(schemaContext: schema, underlyingType: (System.Type)(System.Type)typeof(List<CastItem>));
                }
            }
            public class Derived : Descriptor
            {
                public Derived(XamlSchemaContext schema) : base(schemaContext: schema, underlyingType: (System.Type)typeof(List<InitializerItem>)) { }
            }
            public class ThreeArgumentDerived : Descriptor
            {
                public ThreeArgumentDerived(XamlSchemaContext schema, XamlTypeInvoker invoker)
                    : base(invoker: invoker, underlyingType: typeof(ThreeArgumentInitializerItem[]), schemaContext: schema) { }
            }
            """,
            contractSource: SchemaConstructorContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("!global::RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::ExplicitItem>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::TargetTypedItem[]))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::NamedItem>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::InitializerItem>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::ThreeArgumentInitializerItem[]))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::SharedItem>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::CastItem>))").Length).IsEqualTo(expectedSplitCount);
    }

    /// <summary>Indirect expressions and unrelated constructors do not imply registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlTypeConstructorsIgnoreIndirectExpressionsAndDecoys()
    {
        var result = Generate(
            """
            using System;
            using System.Collections.Generic;
            using System.Xaml;
            public class IndirectItem { }
            public class CastItem { }
            public class OverloadItem { }
            public class LookalikeItem { }
            public class PlainItem { }
            namespace Other
            {
                public class XamlType
                {
                    public XamlType(Type underlyingType, XamlSchemaContext schemaContext) { }
                }
            }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    Type indirect = typeof(List<IndirectItem>);
                    _ = new XamlType(indirect, schema);
                    _ = new XamlType((Type)(object)typeof(List<CastItem>), schema);
                    _ = new XamlType(value: typeof(List<OverloadItem>), schemaContext: schema);
                    _ = new Other.XamlType(typeof(List<LookalikeItem>), schema);
                    _ = new XamlType(typeof(PlainItem), schema);
                }
            }
            """,
            contractSource: SchemaConstructorContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unnameable constructed types are diagnosed and unbound definitions are ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlTypeConstructorsDiagnoseUnnameableShapes()
    {
        const int expectedDiagnostics = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public class Consumer<T>
            {
                private class Hidden { }
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlType((System.Type)typeof(List<Hidden>), schema);
                    _ = new XamlType(typeof(T[]), schema);
                    _ = new XamlType(typeof(List<>), schema);
                }
            }
            """,
            contractSource: SchemaConstructorContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        var count = 0;
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Id == ExplicitRegistrationDiagnostic)
            {
                count++;
                var text = await diagnostic.Location.SourceTree!.GetTextAsync();
                await Assert.That(text.ToString(diagnostic.Location.SourceSpan).StartsWith("typeof(", StringComparison.Ordinal)).IsTrue();
            }
        }

        await Assert.That(count).IsEqualTo(expectedDiagnostics);
        await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Incompatible schema registries and constructor overloads do not produce registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlTypeConstructorsRequireMatchingContracts()
    {
        const string twoArguments = "public class Consumer { public object Build(System.Xaml.XamlSchemaContext schema) => new System.Xaml.XamlType(typeof(int[]), schema); }";
        var noSwitch = SchemaConstructorContracts.Replace("public static bool DynamicCodeFallbackEnabled => false;", "public static int DynamicCodeFallbackEnabled => 0;", StringComparison.Ordinal);
        var missing = Generate(twoArguments, contractSource: noSwitch);
        await Assert.That(missing.Errors).IsEqualTo(string.Empty);
        await Assert.That(missing.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();

        const string threeArguments = "public class Consumer { public object Build(System.Xaml.XamlSchemaContext schema) => new System.Xaml.XamlType(typeof(int[]), schema, new object()); }";
        var wrongInvoker = SchemaConstructorContracts.Replace("System.Xaml.Schema.XamlTypeInvoker invoker", "object invoker", StringComparison.Ordinal);
        var incompatible = Generate(threeArguments, contractSource: wrongInvoker);
        await Assert.That(incompatible.Errors).IsEqualTo(string.Empty);
        await Assert.That(incompatible.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }
}
