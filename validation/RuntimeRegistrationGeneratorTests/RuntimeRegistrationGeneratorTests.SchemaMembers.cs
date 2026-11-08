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
            public class XamlType
            {
                public XamlType() { }
                public XamlType(System.Type underlyingType, XamlSchemaContext schemaContext) { }
                public XamlType(System.Type underlyingType, XamlSchemaContext schemaContext, Schema.XamlTypeInvoker invoker) { }
            }
            public class XamlSchemaContext { public virtual XamlType GetXamlType(System.Type type) => new(); }
            public class XamlObjectReaderSettings { }
            public class XamlObjectReader
            {
                public XamlObjectReader(object instance) { }
                public XamlObjectReader(object instance, XamlSchemaContext schema) { }
            }
            public class XamlObjectWriterSettings { public object RootObjectInstance { get; set; } }
        }
        namespace System.Xaml.Schema { public class XamlTypeInvoker { } }
        namespace RPF
        {
            public static class XamlSchemaMemberRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
                public static void RegisterHandlerType(System.Type type) { }
            }
        }
        namespace System.Windows.Markup
        {
            [System.AttributeUsage(System.AttributeTargets.Class, Inherited = true)]
            public sealed class XamlSetMarkupExtensionAttribute : System.Attribute
            {
                public XamlSetMarkupExtensionAttribute(string handler) { }
            }
            [System.AttributeUsage(System.AttributeTargets.Class, Inherited = true)]
            public sealed class XamlSetTypeConverterAttribute : System.Attribute
            {
                public XamlSetTypeConverterAttribute(string handler) { }
            }
        }
        """;

    /// <summary>Registers only discovered exact owners with declared or inherited XAML handler attributes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaHandlerTypesRegisterAttributedKnownTypes()
    {
        var result = Generate(
            """
            using System.Windows.Markup;
            using System.Xaml;
            [XamlSetMarkupExtension("BaseHandler")]
            public class BaseOwner { }
            public class InheritedOwner : BaseOwner { }
            [XamlSetMarkupExtension("OverrideHandler")]
            [XamlSetTypeConverter("ConverterHandler")]
            public class OverrideOwner : BaseOwner { }
            [XamlSetTypeConverter("ConverterHandler")]
            public class WriterOwner { }
            [XamlSetTypeConverter("NestedHandler")]
            public class NestedOwner { }
            public class ReaderRoot { public NestedOwner Value { get; set; } }
            [XamlSetMarkupExtension("UnusedHandler")]
            public class UnusedOwner { }
            public class PlainOwner { }
            namespace Other
            {
                public sealed class XamlSetMarkupExtensionAttribute : System.Attribute { }
                [XamlSetMarkupExtension] public class ImpostorOwner { }
            }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema)
                {
                    _ = new XamlObjectReader(new InheritedOwner());
                    _ = new XamlObjectReader(new InheritedOwner());
                    _ = new XamlObjectReader(new ReaderRoot { Value = new NestedOwner() });
                    _ = schema.GetXamlType(typeof(OverrideOwner));
                    _ = schema.GetXamlType(typeof(OverrideOwner));
                    _ = new XamlObjectWriterSettings { RootObjectInstance = new WriterOwner() };
                    _ = schema.GetXamlType(typeof(PlainOwner));
                    _ = schema.GetXamlType(typeof(Other.ImpostorOwner));
                }
            }
            """, contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "InheritedOwner", "OverrideOwner", "WriterOwner", "NestedOwner" })
        {
            var call = $"XamlSchemaMemberRegistry.RegisterHandlerType(typeof(global::{name}))";
            var first = result.Source.IndexOf(call, StringComparison.Ordinal);
            await Assert.That(first >= 0).IsTrue();
            await Assert.That(result.Source.LastIndexOf(call, StringComparison.Ordinal)).IsEqualTo(first);
        }

        foreach (var name in new[] { "BaseOwner", "UnusedOwner", "PlainOwner", "ReaderRoot", "Other.ImpostorOwner" })
        {
            await Assert.That(result.Source.Contains($"XamlSchemaMemberRegistry.RegisterHandlerType(typeof(global::{name}))", StringComparison.Ordinal)).IsFalse();
        }

        var guard = result.Source.IndexOf("if (!global::RPF.XamlSchemaMemberRegistry.ReflectionFallbackEnabled)", StringComparison.Ordinal);
        var handler = result.Source.IndexOf("XamlSchemaMemberRegistry.RegisterHandlerType", StringComparison.Ordinal);
        await Assert.That(guard >= 0 && handler > guard).IsTrue();
        await Assert.That(result.Source.IndexOf('}', guard) > handler).IsTrue();
    }

    /// <summary>Direct XamlType constructors discover only exact attributed handler owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaHandlerTypesRegisterDirectXamlTypeConstructorOwners()
    {
        var result = Generate(
            """
            using System;
            using System.Windows.Markup;
            using System.Xaml;
            using System.Xaml.Schema;
            [XamlSetMarkupExtension("Handle")] public class TwoArguments { }
            [XamlSetTypeConverter("Handle")] public class ThreeArguments { }
            [XamlSetMarkupExtension("Handle")] public class NamedArguments { }
            [XamlSetMarkupExtension("Handle")] public class CastArguments { }
            [XamlSetMarkupExtension("Handle")] public class BaseOwner { }
            public class InheritedOwner : BaseOwner { }
            [XamlSetMarkupExtension("Handle")] public class IndirectOwner { }
            [XamlSetMarkupExtension("Handle")] public class ObjectCastOwner { }
            [XamlSetMarkupExtension("Handle")] public class DecoyOwner { }
            [XamlSetMarkupExtension("Handle")] public class PrimaryOwner { }
            public class PlainOwner { }
            namespace First { [XamlSetMarkupExtension("Handle")] public class SameName { } }
            namespace Second { [XamlSetMarkupExtension("Handle")] public class SameName { } }
            public class Decoy { public Decoy(Type type, XamlSchemaContext schema) { } }
            public class DerivedTwo : XamlType { public DerivedTwo(XamlSchemaContext schema) : base(typeof(InheritedOwner), schema) { } }
            public class PrimaryDerived(XamlSchemaContext schema) : XamlType(typeof(PrimaryOwner), schema) { }
            public class DerivedThree : XamlType { public DerivedThree(XamlSchemaContext schema, XamlTypeInvoker invoker)
                : base(invoker: invoker, schemaContext: schema, underlyingType: typeof(First.SameName)) { } }
            public class Consumer
            {
                public void Build(XamlSchemaContext schema, XamlTypeInvoker invoker)
                {
                    _ = new XamlType(typeof(TwoArguments), schema);
                    _ = new XamlType(typeof(TwoArguments), schema, invoker);
                    _ = new XamlType(typeof(ThreeArguments), schema, invoker);
                    _ = new XamlType(schemaContext: schema, underlyingType: typeof(NamedArguments));
                    _ = new XamlType((Type)(Type)typeof(CastArguments), schema);
                    _ = new XamlType(typeof(Second.SameName), schema);
                    _ = new XamlType(typeof(PlainOwner), schema);
                    Type type = typeof(IndirectOwner);
                    _ = new XamlType(type, schema);
                    _ = new XamlType((Type)(object)typeof(ObjectCastOwner), schema);
                    _ = new Decoy(typeof(DecoyOwner), schema);
                }
            }
            """, contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var name in new[] { "TwoArguments", "ThreeArguments", "NamedArguments", "CastArguments", "InheritedOwner", "PrimaryOwner", "First.SameName", "Second.SameName" })
        {
            var call = $"XamlSchemaMemberRegistry.RegisterHandlerType(typeof(global::{name}))";
            var first = result.Source.IndexOf(call, StringComparison.Ordinal);
            await Assert.That(first >= 0).IsTrue();
            await Assert.That(result.Source.LastIndexOf(call, StringComparison.Ordinal)).IsEqualTo(first);
        }

        foreach (var name in new[] { "BaseOwner", "IndirectOwner", "ObjectCastOwner", "DecoyOwner", "PlainOwner" })
        {
            await Assert.That(result.Source.Contains($"XamlSchemaMemberRegistry.RegisterHandlerType(typeof(global::{name}))", StringComparison.Ordinal)).IsFalse();
        }

        await Assert.That(result.Source.Contains("XamlSchemaMemberRegistry.Register(typeof(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Older runtime registries without handler registration still generate schema metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaHandlerRegistrationRequiresRuntimeSupport()
    {
        var contract = SchemaMemberContracts.Replace("public static void RegisterHandlerType(System.Type type) { }", string.Empty, StringComparison.Ordinal);
        var result = Generate(
            """
            [System.Windows.Markup.XamlSetMarkupExtension("Handle")]
            public class Owner { }
            public class Consumer
            {
                public object Build() => new System.Xaml.XamlSchemaContext().GetXamlType(typeof(Owner));
            }
            """, contractSource: contract);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlSchemaMemberRegistry.Register(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlSchemaMemberRegistry.RegisterHandlerType", StringComparison.Ordinal)).IsFalse();
    }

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
