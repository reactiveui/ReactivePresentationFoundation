// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Validation;

/// <summary>Checks automatic registrations for source value serializer attributes.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The registry call prefix used in generated code.</summary>
    private const string SerializerRegistryCall = "XamlValueSerializerRegistry.Register";

    /// <summary>Provides standalone serializer contracts without WindowsBase.</summary>
    private const string SerializerContracts = """
        namespace System.Windows.Markup
        {
            public interface IValueSerializerContext { }
            public abstract class ValueSerializer
            {
                public static ValueSerializer GetSerializerFor(System.Type type) => null!;
                public static ValueSerializer GetSerializerFor(System.Type type, IValueSerializerContext context) => null!;
                public static ValueSerializer GetSerializerFor(System.ComponentModel.PropertyDescriptor descriptor) => null!;
            }
        }
        namespace RPF
        {
            public static class XamlValueSerializerRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static bool ConverterReflectionFallbackEnabled => false;
                public static void RegisterValueType(System.Type type) { }
                public static void RegisterSerializerType(System.Type type) { }
            }
            public static class XamlValueSerializerRegistration<T>
            {
                public static void RegisterConverter() { }
            }
        }
        """;

    /// <summary>Type, property and method attributes register only their relevant exact types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerAttributesGenerateRegistrations()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Windows.Markup;
            public sealed class Serializer : ValueSerializer { }
            [ValueSerializer(typeof(Serializer))]
            public partial class Value { }
            [ValueSerializer("Unknown, Assembly")]
            public class StringValue { }
            [ValueSerializer((System.Type)null!)]
            public class NullValue { }
            public partial class Value { }
            public class Owner
            {
                [ValueSerializer(typeof(Serializer))]
                public object Property { get; set; } = null!;
                [ValueSerializer(typeof(Serializer))]
                public object GetValue() => null!;
            }
            public class RpfGeneratedValueSerializerRegistrations { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterValueType(typeof(global::Value))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::StringValue))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::NullValue))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::Serializer))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Owner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("!global::RPF.XamlValueSerializerRegistry.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedValueSerializerRegistrations_", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Simple assembly-qualified names preserve exact source serializers without resolving complex names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringSerializerAttributesRegisterResolvableTypes()
    {
        const int once = 2;
        var result = Generate(
            """
            using System.Windows.Markup;
            public class Outer { public sealed class NestedSerializer : ValueSerializer { } }
            public sealed class PropertySerializer : ValueSerializer { }
            public sealed class MissingSerializer : ValueSerializer { }
            public sealed class ComplexSerializer : ValueSerializer { }
            public sealed class CaseSerializer : ValueSerializer { }
            public static class Names { public const string Nested = "Outer+NestedSerializer, GeneratorConsumer"; }
            [ValueSerializer(Names.Nested)] public class Value { }
            [ValueSerializer("MissingSerializer, Missing")] public class Missing { }
            [ValueSerializer("ComplexSerializer, GeneratorConsumer, Version=1.0.0.0")] public class Complex { }
            [ValueSerializer("caseserializer, GeneratorConsumer")] public class Case { }
            public class Owner { [ValueSerializer("PropertySerializer, generatorconsumer")] public object Value { get; set; } = null!; }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::Outer.NestedSerializer))").Length).IsEqualTo(once);
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::PropertySerializer))").Length).IsEqualTo(once);
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::MissingSerializer))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::ComplexSerializer))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::CaseSerializer))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Full assembly display names are matched component by component.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringSerializerAttributesMatchAssemblyIdentity()
    {
        var result = Generate(
            """
            using System.Windows.Markup;
            public sealed class Match : ValueSerializer { }
            public sealed class Partial : ValueSerializer { }
            public sealed class PropertyMatch : ValueSerializer { }
            public sealed class VersionMismatch : ValueSerializer { }
            public sealed class CultureMismatch : ValueSerializer { }
            public sealed class TokenMismatch : ValueSerializer { }
            public sealed class Duplicate : ValueSerializer { }
            public sealed class Unknown : ValueSerializer { }
            public sealed class Malformed : ValueSerializer { }
            [ValueSerializer("Match, GeneratorConsumer, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null")] public class A { }
            [ValueSerializer("Partial, GeneratorConsumer, Culture=neutral")] public class PartialValue { }
            public class Owner { [ValueSerializer("PropertyMatch, GeneratorConsumer, Version=0.0.0.0")] public object Value { get; set; } = null!; }
            [ValueSerializer("VersionMismatch, GeneratorConsumer, Version=9.0.0.0")] public class B { }
            [ValueSerializer("CultureMismatch, GeneratorConsumer, Culture=fr-FR")] public class C { }
            [ValueSerializer("TokenMismatch, GeneratorConsumer, PublicKeyToken=0011223344556677")] public class D { }
            [ValueSerializer("Duplicate, GeneratorConsumer, Version=0.0.0.0, Version=0.0.0.0")] public class E { }
            [ValueSerializer("Unknown, GeneratorConsumer, Retargetable=Yes")] public class F { }
            [ValueSerializer("Malformed, GeneratorConsumer, Version=bad")] public class G { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::Match))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::Partial))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::PropertyMatch))", StringComparison.Ordinal)).IsTrue();
        foreach (var name in new[] { "VersionMismatch", "CultureMismatch", "TokenMismatch", "Duplicate", "Unknown", "Malformed" })
        {
            await Assert.That(result.Source.Contains($"RegisterSerializerType(typeof(global::{name}))", StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>A real strong-name token can match a referenced framework assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringSerializerAttributesMatchStrongNamedAssembly()
    {
        var name = SymbolDisplay.FormatLiteral(typeof(string).AssemblyQualifiedName!, true);
        var result = Generate($"[System.Windows.Markup.ValueSerializer({name})] public class Value {{ }}", contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(string))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Private and open attributed types are diagnosed instead of breaking generated compilation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnnameableSerializerTypesAreDiagnosed()
    {
        var result = Generate(
            """
            using System.Windows.Markup;
            public sealed class Serializer : ValueSerializer { }
            public class Outer
            {
                [ValueSerializer(typeof(HiddenSerializer))]
                private sealed class Hidden { }
                private sealed class HiddenSerializer : ValueSerializer { }
            }
            [ValueSerializer(typeof(Serializer))] public class Generic<T> { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.Location.IsInSource)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Outer.Hidden))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::Outer.HiddenSerializer))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Generic", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unrelated attributes and absent registry contracts do not generate registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerGenerationRequiresMatchingContracts()
    {
        var result = Generate(
            """
            using System;
            namespace Other { public sealed class ValueSerializerAttribute(Type type) : Attribute { } }
            [Other.ValueSerializer(typeof(string))] public class Value { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var absent = Generate("public class Value { }", contractSource: "namespace Empty { public class Contract { } }");
        await Assert.That(absent.Errors).IsEqualTo(string.Empty);
        await Assert.That(absent.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var incompatible = Generate(
            "[System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }",
            contractSource: SerializerContracts.Replace("RegisterSerializerType(System.Type type)", "RegisterSerializerType<T>(System.Type type)", StringComparison.Ordinal));
        await Assert.That(incompatible.Errors).IsEqualTo(string.Empty);
        await Assert.That(incompatible.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
        var missingSwitch = Generate(
            "[System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }",
            contractSource: SerializerContracts.Replace("public static bool ReflectionFallbackEnabled => false;", string.Empty, StringComparison.Ordinal));
        await Assert.That(missingSwitch.Errors).IsEqualTo(string.Empty);
        await Assert.That(missingSwitch.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A source-defined attribute impersonating the framework name is not treated as the framework attribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShadowedSerializerAttributeIsIgnored()
    {
        var result = Generate(
            """
            namespace System.Windows.Markup
            {
                public sealed class ValueSerializerAttribute(System.Type type) : System.Attribute { }
            }
            [System.Windows.Markup.ValueSerializer(typeof(string))] public class Value { }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(SerializerRegistryCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Only direct typeof calls to the genuine type overload are discovered, including named arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerTypeCallsUseSemanticArguments()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System;
            using System.ComponentModel;
            using System.Windows.Markup;
            using static System.Windows.Markup.ValueSerializer;
            public class Plain { }
            public class Named { }
            public class Ignored { }
            public class Other { public static void GetSerializerFor(Type type) { } }
            public class Consumer
            {
                public void Use(Type indirect, PropertyDescriptor descriptor)
                {
                    _ = ValueSerializer.GetSerializerFor((typeof(Plain)));
                    _ = GetSerializerFor(context: null!, type: typeof(Named));
                    _ = ValueSerializer.GetSerializerFor(typeof(Plain));
                    _ = ValueSerializer.GetSerializerFor(indirect);
                    _ = ValueSerializer.GetSerializerFor(descriptor);
                    Other.GetSerializerFor(typeof(Ignored));
                }
            }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterValueType(typeof(global::Plain))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Named))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Ignored))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Known inherited class and interface serializer types are preserved without replacing provider selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerTypeCallsPreserveHierarchyCandidates()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Windows.Markup;
            public class BaseSerializer : ValueSerializer { }
            public class InterfaceSerializer : ValueSerializer { }
            [ValueSerializer(typeof(BaseSerializer))] public class Base { }
            [ValueSerializer(typeof(InterfaceSerializer))] public interface IContract { }
            public class Derived : Base, IContract { }
            public class Consumer { public object Use() => ValueSerializer.GetSerializerFor(typeof(Derived)); }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Derived))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::BaseSerializer))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("RegisterSerializerType(typeof(global::InterfaceSerializer))").Length).IsEqualTo(expectedSplitCount);
    }

    /// <summary>Referenced assemblies without the generator still contribute statically declared hierarchy serializers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerTypeCallsInspectExternalHierarchy()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(CreateContractsReference(SerializerContracts, references));
        var external = CSharpCompilation.Create(
            "ExternalSerializers",
            [CSharpSyntaxTree.ParseText("""
                using System.Windows.Markup;
                namespace External
                {
                    public class ExternalSerializer : ValueSerializer { }
                    [ValueSerializer("External.ExternalSerializer, ExternalSerializers, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null")] public class Base { }
                    public class Derived : Base { }
                }
                """)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(external.Emit(stream).Success).IsTrue();
        var result = Generate(
            "public class Consumer { public object Use() => System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(External.Derived)); }",
            MetadataReference.CreateFromImage(stream.ToArray()),
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::External.Derived))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterSerializerType(typeof(global::External.ExternalSerializer))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Direct calls diagnose unnameable types at the typeof use site.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerTypeCallsDiagnoseUnnameableTypes()
    {
        const int expectedDiagnostics = 2;
        var result = Generate(
            """
            using System.Windows.Markup;
            public class Consumer<T>
            {
                private sealed class Hidden { }
                public void Use()
                {
                    _ = ValueSerializer.GetSerializerFor(typeof(Hidden));
                    _ = ValueSerializer.GetSerializerFor(typeof(T));
                }
            }
            """,
            contractSource: SerializerContracts);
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
    }

    /// <summary>Direct converter-bearing calls use the available lifecycle registry under the independent converter switch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerTypeCallsRegisterDeclaredConverters()
    {
        const string source = """
            using System.ComponentModel;
            using System.Windows.Markup;
            [TypeConverter(typeof(TypeConverter))] public class Converted { }
            [TypeConverter("")] public class EmptyDerived : Converted { }
            [TypeConverter(typeof(TypeConverter))] public interface IConverted { }
            public class InterfaceValue : IConverted { }
            [TypeConverter(typeof(TypeConverter))] internal interface IHidden { }
            public class HiddenInterfaceValue : IHidden { }
            [TypeConverter("")] public class Empty { }
            [TypeConverter(typeof(TypeConverter))] public enum Choice { A }
            public class Consumer
            {
                public void Use()
                {
                    _ = ValueSerializer.GetSerializerFor(typeof(Converted));
                    _ = ValueSerializer.GetSerializerFor(typeof(EmptyDerived));
                    _ = ValueSerializer.GetSerializerFor(typeof(InterfaceValue));
                    _ = ValueSerializer.GetSerializerFor(typeof(HiddenInterfaceValue));
                    _ = ValueSerializer.GetSerializerFor(typeof(Empty));
                    _ = ValueSerializer.GetSerializerFor(typeof(Choice));
                }
            }
            """;
        var standalone = Generate(source, contractSource: SerializerContracts);
        await Assert.That(standalone.Errors).IsEqualTo(string.Empty);
        await Assert.That(standalone.Source.Contains("!global::RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::Converted>.RegisterConverter()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::EmptyDerived>.RegisterConverter()", StringComparison.Ordinal)).IsFalse();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::InterfaceValue>.RegisterConverter()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::HiddenInterfaceValue>.RegisterConverter()", StringComparison.Ordinal)).IsFalse();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::Empty>.RegisterConverter()", StringComparison.Ordinal)).IsFalse();
        await Assert.That(standalone.Source.Contains("RPF.XamlValueSerializerRegistration<global::Choice>.RegisterConverter()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(standalone.Source.Contains("global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Array.Exists(standalone.Diagnostics, static diagnostic => diagnostic.Id == "RPFAOT003" && diagnostic.Location.IsInSource)).IsTrue();
        var runtime = Generate(
            source,
            contractSource: SerializerContracts + """
                namespace RPF
                {
                    public static class RuntimeTypeRegistry { public static bool ReflectionFallbackEnabled => false; }
                    public static class RuntimeTypeRegistration<T> { public static void RegisterConverter() { } }
                }
                """);
        await Assert.That(runtime.Errors).IsEqualTo(string.Empty);
        await Assert.That(runtime.Source.Contains("RPF.RuntimeTypeRegistration<global::Converted>.RegisterConverter()", StringComparison.Ordinal)).IsTrue();
        const string convertedRegistration = "RPF.RuntimeTypeRegistration<global::Converted>.RegisterConverter()";
        await Assert.That(runtime.Source.IndexOf(convertedRegistration, StringComparison.Ordinal)).IsEqualTo(runtime.Source.LastIndexOf(convertedRegistration, StringComparison.Ordinal));
    }

    /// <summary>A source-defined converter attribute shadowing the framework type is not treated as framework metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShadowedConverterAttributeDoesNotGenerateConverterRegistration()
    {
        var result = Generate(
            """
            namespace System.ComponentModel
            {
                public sealed class TypeConverterAttribute(System.Type type) : System.Attribute { }
            }
            [System.ComponentModel.TypeConverter(typeof(string))] public class Value { }
            public class Consumer
            {
                public object Use() => System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(Value));
            }
            """,
            contractSource: SerializerContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Value))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlValueSerializerRegistration<global::Value>.RegisterConverter()", StringComparison.Ordinal)).IsFalse();
    }
}
