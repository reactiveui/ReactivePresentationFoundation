// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks discovery of directly named XAML schema types.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The schema registry call emitted by the generator.</summary>
    private const string SchemaTypeRegistrationCall = "XamlSchemaTypeRegistry.Register";

    /// <summary>Minimal schema lookup and registration contracts.</summary>
    private const string SchemaTypeContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlSchemaContext
            {
                public virtual XamlType GetXamlType(System.Type type) => new();
                public XamlType GetXamlType(string name) => new();
                public XamlType GetXamlType(object value) => new();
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

    /// <summary>Direct type lookups register exact closed generic and array identities once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectXamlSchemaTypeLookupsRegisterExactShapes()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using Context = System.Xaml.XamlSchemaContext;
            using RuntimeType = System.Type;
            public sealed class RpfGeneratedSchemaTypeRegistrations { }
            public sealed class Item { }
            public sealed class CastOnlyItem { }
            public sealed class ConditionalItem { }
            public class Outer<T> { public sealed class Inner { } }
            public sealed class OverrideContext : Context
            {
                public override System.Xaml.XamlType GetXamlType(System.Type type) => base.GetXamlType(type);
            }
            public sealed class Consumer
            {
                public void Build(Context schema)
                {
                    _ = schema.GetXamlType(typeof(List<Item>));
                    _ = schema.GetXamlType((typeof(List<Item>)));
                    _ = schema.GetXamlType((System.Type)(System.Type)typeof(List<CastOnlyItem>));
                    _ = schema.GetXamlType(type: (RuntimeType)typeof(List<CastOnlyItem>));
                    _ = schema.GetXamlType(type: typeof(List<Item>));
                    _ = schema.GetXamlType(typeof(Item[]));
                    _ = schema.GetXamlType(typeof(Item[,]));
                    _ = schema.GetXamlType(typeof(List<Item[]>));
                    _ = new Context().GetXamlType(typeof(Item[][]));
                    _ = new OverrideContext().GetXamlType(typeof(System.Span<int>));
                    _ = schema.GetXamlType(typeof(Outer<int>.Inner));
                    _ = schema?.GetXamlType(typeof(List<ConditionalItem>));
                }
            }
            """,
            contractSource: SchemaTypeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedSchemaTypeRegistrations_", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("!global::RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::Item>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::CastOnlyItem>))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlSchemaTypeRegistry.Register(typeof(global::Item[]))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::Item[,]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::Item[]>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::Item[][]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::System.Span<int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::Outer<int>.Inner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaTypeRegistry.Register(typeof(global::System.Collections.Generic.List<global::ConditionalItem>))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Indirect arguments, dynamic calls and unrelated methods do not imply registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlSchemaTypeDiscoveryIgnoresIndirectAndUnrelatedCalls()
    {
        var result = Generate(
            """
            using System;
            using System.Collections.Generic;
            using System.Xaml;
            public sealed class VariableItem { }
            public sealed class CastItem { }
            public sealed class DynamicItem { }
            public sealed class DecoyItem { }
            public sealed class OverloadItem { }
            public sealed class PlainItem { }
            public sealed class HiddenItem { }
            public sealed class Decoy { public object GetXamlType(Type type) => null; }
            public sealed class Shadow : XamlSchemaContext
            {
                public new XamlType GetXamlType(Type type) => new();
            }
            public sealed class Consumer
            {
                public void Build(XamlSchemaContext schema, dynamic dynamicSchema)
                {
                    Type value = typeof(List<VariableItem>);
                    _ = schema.GetXamlType(value);
                    _ = schema.GetXamlType((Type)(object)typeof(List<CastItem>));
                    _ = dynamicSchema.GetXamlType(typeof(List<DynamicItem>));
                    _ = new Decoy().GetXamlType(typeof(List<DecoyItem>));
                    _ = schema.GetXamlType(typeof(List<DecoyItem>).Name);
                    _ = schema.GetXamlType(value: typeof(List<OverloadItem>));
                    _ = schema.GetXamlType(typeof(PlainItem));
                    _ = new Shadow().GetXamlType(typeof(List<HiddenItem>));
                }
            }
            """,
            contractSource: SchemaTypeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Open and inaccessible shapes are diagnosed instead of generating invalid type arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlSchemaTypeUnnameableShapesRequireExplicitRegistration()
    {
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Xaml;
            public sealed class Consumer<T>
            {
                private sealed class Hidden { }
                public void Build(XamlSchemaContext schema)
                {
                    _ = schema.GetXamlType((System.Type)typeof(List<Hidden>));
                    _ = schema.GetXamlType(typeof(T[]));
                    _ = schema.GetXamlType(typeof(List<>));
                }
            }
            """,
            contractSource: SchemaTypeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Incomplete or incompatible registration contracts must not produce broken source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlSchemaTypeRequiresAccessibleRegistrationContract()
    {
        const string source = "public class Consumer { public object Build(System.Xaml.XamlSchemaContext schema) => schema.GetXamlType(typeof(int[])); }";
        var hiddenRegistry = SchemaTypeContracts.Replace("public static class XamlSchemaTypeRegistry", "internal static class XamlSchemaTypeRegistry", StringComparison.Ordinal);
        var wrongMethod = SchemaTypeContracts.Replace("public static void Register(System.Type type) { }", "public static void Register(int value) { }", StringComparison.Ordinal);
        var wrongReturn = SchemaTypeContracts.Replace("public static void Register(System.Type type) { }", "public static int Register(System.Type type) => 0;", StringComparison.Ordinal);
        var byRefReturn = SchemaTypeContracts.Replace(
            "public virtual XamlType GetXamlType(System.Type type) => new();",
            "private XamlType value = new(); public ref XamlType GetXamlType(System.Type type) => ref value;",
            StringComparison.Ordinal);
        var wrongSwitch = SchemaTypeContracts.Replace("public static bool DynamicCodeFallbackEnabled => false;", "public static int DynamicCodeFallbackEnabled => 0;", StringComparison.Ordinal);
        foreach (var contract in new[] { hiddenRegistry, wrongMethod, wrongReturn, byRefReturn, wrongSwitch })
        {
            var result = Generate(source, contractSource: contract);
            await Assert.That(result.Errors).IsEqualTo(string.Empty);
            await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>A consumer type must not redirect generated calls away from the actual registry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XamlSchemaTypeRegistryShadowRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF
            {
                public static class XamlSchemaTypeRegistry
                {
                    public static bool DynamicCodeFallbackEnabled => false;
                    public static void Register(System.Type type) { }
                }
            }
            public class Consumer
            {
                public object Build(System.Xaml.XamlSchemaContext schema) => schema.GetXamlType(typeof(int[]));
            }
            """,
            contractSource: SchemaTypeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SchemaTypeRegistrationCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }
}
