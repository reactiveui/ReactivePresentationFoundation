// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Generators.Tests;

/// <summary>Checks that registries which keep all members never receive the reflection types of the base class library.</summary>
public sealed class ReflectionMetadataRegistrationTests
{
    /// <summary>The generated call that records an empty attribute reader for <see cref="Type"/>.</summary>
    private const string TypeReaderCall = "RegisterValueTypeAttributeReader(typeof(global::System.Type), static () => global::System.ComponentModel.AttributeCollection.Empty);";

    /// <summary>The generated call that records the declared converter attribute of an annotated type.</summary>
    private const string ConvertedReaderCall = "RegisterValueTypeAttributeReader(typeof(global::Converted), static () => new global::System.ComponentModel.AttributeCollection(";

    /// <summary>The generated creation of the converter attribute of the annotated type.</summary>
    private const string ConvertedAttribute = "new global::System.ComponentModel.TypeConverterAttribute(typeof(global::System.ComponentModel.TypeConverter))";

    /// <summary>The generated call that registers <see cref="Type"/> with all members.</summary>
    private const string TypeValueCall = "RegisterValueType(typeof(global::System.Type))";

    /// <summary>The generated call that records <see cref="Type"/> without schema members.</summary>
    private const string TypeMemberlessCall = "RegisterMemberless(typeof(global::System.Type))";

    /// <summary>The generated call that registers <see cref="Type"/> with its schema members.</summary>
    private const string TypeSchemaCall = "XamlSchemaMemberRegistry.Register(typeof(global::System.Type))";

    /// <summary>The source that asks for the serializers of a reflection type, a reflection member type and an ordinary type.</summary>
    private const string SerializerSource = """
        using System.Windows.Markup;
        public class Plain { }
        public class Consumer
        {
            public void Build()
            {
                _ = ValueSerializer.GetSerializerFor(typeof(System.Type));
                _ = ValueSerializer.GetSerializerFor(typeof(System.Reflection.MethodInfo));
                _ = ValueSerializer.GetSerializerFor(typeof(System.Reflection.Assembly));
                _ = ValueSerializer.GetSerializerFor(typeof(Plain));
            }
        }
        """;

    /// <summary>The source that asks for the schema types of a reflection type and an ordinary type.</summary>
    private const string SchemaSource = """
        using System.Xaml;
        public class Plain { }
        public class Consumer
        {
            public void Build(XamlSchemaContext schema)
            {
                _ = schema.GetXamlType(typeof(System.Type));
                _ = schema.GetXamlType(typeof(Plain));
            }
        }
        """;

    /// <summary>The source that asks for the serializers of a type with annotated public members, with and without a converter attribute.</summary>
    private const string AnnotatedSerializerSource = """
        using System.ComponentModel;
        using System.Diagnostics.CodeAnalysis;
        using System.Windows.Markup;
        public class Registry
        {
            public static void Make([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] System.Type type) { }
        }
        [TypeConverter(typeof(TypeConverter))]
        public class Converted
        {
            public static void Make([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] System.Type type) { }
        }
        public class Consumer
        {
            public void Build()
            {
                _ = ValueSerializer.GetSerializerFor(typeof(Registry));
                _ = ValueSerializer.GetSerializerFor(typeof(Converted));
            }
        }
        """;

    /// <summary>The source that asks for the serializers of types that nest an enum directly, through a base class and inside a nested class.</summary>
    private const string NestedEnumSource = """
        using System.ComponentModel;
        using System.Windows.Markup;
        public class Plain { }
        [TypeConverter(typeof(TypeConverter))]
        public class Holder
        {
            private enum Kind { A, B }
        }
        public class Derived : Holder { }
        public class Deep
        {
            private class Inner
            {
                public enum Mode { On, Off }
            }
        }
        public class Consumer
        {
            public void Build()
            {
                _ = ValueSerializer.GetSerializerFor(typeof(Plain));
                _ = ValueSerializer.GetSerializerFor(typeof(Holder));
                _ = ValueSerializer.GetSerializerFor(typeof(Derived));
                _ = ValueSerializer.GetSerializerFor(typeof(Deep));
            }
        }
        """;

    /// <summary>The serializer contracts of a registry that can record an attribute reader.</summary>
    private const string ReaderContracts = """
        namespace System.Windows.Markup
        {
            public interface IValueSerializerContext { }
            public abstract class ValueSerializer
            {
                public static ValueSerializer GetSerializerFor(System.Type type) => null!;
                public static ValueSerializer GetSerializerFor(System.Type type, IValueSerializerContext context) => null!;
            }
        }
        namespace RPF
        {
            public static class XamlValueSerializerRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterValueType(System.Type type) { }
                public static void RegisterValueTypeAttributeReader(System.Type type, System.Func<System.ComponentModel.AttributeCollection> readAttributes) { }
                public static void RegisterSerializerType(System.Type type) { }
            }
        }
        """;

    /// <summary>The serializer contracts of a registry that predates attribute readers.</summary>
    private const string LegacyContracts = """
        namespace System.Windows.Markup
        {
            public interface IValueSerializerContext { }
            public abstract class ValueSerializer
            {
                public static ValueSerializer GetSerializerFor(System.Type type) => null!;
                public static ValueSerializer GetSerializerFor(System.Type type, IValueSerializerContext context) => null!;
            }
        }
        namespace RPF
        {
            public static class XamlValueSerializerRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterValueType(System.Type type) { }
                public static void RegisterSerializerType(System.Type type) { }
            }
        }
        """;

    /// <summary>The schema contracts of a registry that can record a type without members.</summary>
    private const string MemberlessContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlSchemaContext { public virtual XamlType GetXamlType(System.Type type) => new(); }
            public class XamlObjectReaderSettings { }
            public class XamlObjectWriterSettings { public object RootObjectInstance { get; set; } }
        }
        namespace RPF
        {
            public static class XamlSchemaMemberRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
                public static void RegisterHandlerType(System.Type type) { }
                public static void RegisterMemberless(System.Type type) { }
            }
        }
        """;

    /// <summary>The schema contracts of a registry that predates memberless registration.</summary>
    private const string LegacySchemaContracts = """
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlSchemaContext { public virtual XamlType GetXamlType(System.Type type) => new(); }
            public class XamlObjectReaderSettings { }
            public class XamlObjectWriterSettings { public object RootObjectInstance { get; set; } }
        }
        namespace RPF
        {
            public static class XamlSchemaMemberRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
                public static void RegisterHandlerType(System.Type type) { }
            }
        }
        """;

    /// <summary>The runtime contracts that register a converter target.</summary>
    private const string RuntimeContracts = """
        namespace RPF
        {
            public static class RuntimeTypeRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterInitializer(System.Type type) { }
                public static void RegisterPropertyLookup(System.Type type) { }
                public static void RegisterPublicMethodLookup(System.Type type) { }
                public static void RegisterTypeName(System.Type type) { }
            }
            public static class RuntimeTypeRegistration<T>
            {
                public static void RegisterConverter() { }
            }
        }
        """;

    /// <summary>The source with a converter target that has annotated public methods and one that has none.</summary>
    private const string ConverterSource = """
        using System.ComponentModel;
        using System.Diagnostics.CodeAnalysis;
        [TypeConverter(typeof(TypeConverter))]
        public class Plain { }
        [TypeConverter(typeof(TypeConverter))]
        public class Annotated
        {
            public static void Make([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] System.Type type) { }
        }
        """;

    /// <summary>The reflection types of the base class library get an empty attribute reader instead of a registration that keeps every member.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionTypesGetAttributeReaders()
    {
        var result = GeneratorRun.Generate(SerializerSource, ReaderContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(TypeReaderCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::System.Reflection.MethodInfo)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::System.Reflection.Assembly)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(TypeValueCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::System.Reflection.", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>An ordinary value type is still registered with its metadata next to the reflection types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryValueTypesStayRegistered()
    {
        var result = GeneratorRun.Generate(SerializerSource, ReaderContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Plain))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::Plain)", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A type whose public members carry member requirements gets an attribute reader that reports only its declared converter and serializer attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnnotatedValueTypesGetAttributeReaders()
    {
        var result = GeneratorRun.Generate(AnnotatedSerializerSource, ReaderContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::Registry)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(ConvertedReaderCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(ConvertedAttribute, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("AttributeCollection.Empty", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A type with a nested enum, or whose base class has one, gets an attribute reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueTypesWithNestedEnumsGetAttributeReaders()
    {
        var result = GeneratorRun.Generate(NestedEnumSource, ReaderContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::Holder)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::Derived)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader(typeof(global::Deep)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(ConvertedAttribute, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Holder))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Derived))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Deep))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Plain))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A registry without attribute readers keeps the registration of a type with a nested enum.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedEnumTypesKeepValueRegistrationWithoutReaders()
    {
        var result = GeneratorRun.Generate(NestedEnumSource, LegacyContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterValueType(typeof(global::Holder))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A registry without attribute readers keeps the earlier registration for every type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistryWithoutReadersKeepsValueRegistration()
    {
        var result = GeneratorRun.Generate(SerializerSource, LegacyContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(TypeValueCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterValueTypeAttributeReader", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>The reflection types get a memberless schema registration instead of a registration that keeps every member.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionTypesAreRecordedWithoutSchemaMembers()
    {
        var result = GeneratorRun.Generate(SchemaSource, MemberlessContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(TypeMemberlessCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(TypeSchemaCall, StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlSchemaMemberRegistry.Register(typeof(global::Plain))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A schema registry without memberless registration keeps the earlier registration for every type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SchemaRegistryWithoutMemberlessKeepsRegistration()
    {
        var result = GeneratorRun.Generate(SchemaSource, LegacySchemaContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(TypeSchemaCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterMemberless", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A converter target whose public methods carry member requirements is not registered with all its public methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnnotatedConverterTargetsAreNotRegisteredWithAllMethods()
    {
        var result = GeneratorRun.Generate(ConverterSource, RuntimeContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::Plain>.RegisterConverter();", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistration<global::Annotated>", StringComparison.Ordinal)).IsFalse();
    }
}
