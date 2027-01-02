// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using RPF;
using RPF.ValueSerializerAot.ExternalTypes;

namespace RPF.ValueSerializerAot.Tests;

/// <summary>Exercises explicit serializer metadata registration in a source-project consumer.</summary>
[NotInParallel]
public sealed partial class ValueSerializerAotTests
{
    /// <summary>Type and string attributes select fresh instances with explicitly preserved constructors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DiscoversRegisteredSerializers()
    {
        XamlValueSerializerRegistry.RegisterValueType(typeof(TypeModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        XamlValueSerializerRegistry.RegisterValueType(typeof(StringModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(StringSerializer));
        var first = ValueSerializer.GetSerializerFor(typeof(TypeModel));
        var second = ValueSerializer.GetSerializerFor(typeof(TypeModel));
        await Assert.That(first?.GetType()).IsEqualTo(typeof(TypeSerializer));
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(StringModel))?.GetType()).IsEqualTo(typeof(StringSerializer));
    }

    /// <summary>Direct source attributes generate registrations for discovery and activation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceAttributeGeneratesRegistrations()
    {
        AppContext.SetSwitch("RPF.ReflectionFallbackEnabled", true);
        try
        {
            await Assert.That(InitializationProbe.Count).IsEqualTo(0);
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(GeneratedModel))?.GetType().Name).IsEqualTo("GeneratedSerializer");
            await Assert.That(InitializationProbe.Count).IsEqualTo(1);
        }
        finally
        {
            AppContext.SetSwitch("RPF.ReflectionFallbackEnabled", false);
        }
    }

    /// <summary>A string-named serializer is preserved while provider overrides remain authoritative.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringAttributeGeneratesSerializerRegistration()
    {
        await Assert.That(StringInitializationProbe.Count).IsEqualTo(0);
        var first = ValueSerializer.GetSerializerFor(typeof(GeneratedNamedModel));
        await Assert.That(first?.GetType().Name).IsEqualTo("GeneratedNamedSerializer");
        await Assert.That(StringInitializationProbe.Count).IsEqualTo(1);
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        var provider = TypeDescriptor.AddAttributes(typeof(GeneratedNamedModel), new ValueSerializerAttribute(typeof(TypeSerializer)));
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(GeneratedNamedModel))?.GetType()).IsEqualTo(typeof(TypeSerializer));
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(GeneratedNamedModel));
        }

        var restored = ValueSerializer.GetSerializerFor(typeof(GeneratedNamedModel));
        await Assert.That(restored?.GetType().Name).IsEqualTo("GeneratedNamedSerializer");
        await Assert.That(ReferenceEquals(first, restored)).IsFalse();
    }

    /// <summary>An unresolved string declaration still produces the runtime metadata error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnresolvedStringSerializerStillFails()
    {
        await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(MissingNamedModel))).Throws<TypeLoadException>();
    }

    /// <summary>Direct calls register unannotated types and serializers inherited from a library without the generator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectTypeCallsGenerateRegistrations()
    {
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(DirectPlainModel))).IsNull();
        await Assert.That(ValueSerializer.GetSerializerFor(type: typeof(ExternalDerived), context: null!)?.GetType().Name).IsEqualTo("ExternalSerializer");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalNamedDerived))?.GetType().Name).IsEqualTo("ExternalNamedSerializer");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalInterfaceValue))?.GetType().Name).IsEqualTo("InterfaceSerializer");
    }

    /// <summary>Discovers a serializer from a converter declared by an external library.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectTypeCallFindsExternalConverter()
    {
        const string text = "sample";
        var serializer = ValueSerializer.GetSerializerFor(typeof(ExternalConvertible));
        await Assert.That(serializer).IsNotNull();
        var value = serializer!.ConvertFromString(text, null!);
        await Assert.That((value as ExternalConvertible)?.Text).IsEqualTo(text);
        await Assert.That(serializer.ConvertToString(value, null!)).IsEqualTo(text);
    }

    /// <summary>Enum converter registration is generated only where dynamic code is supported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExternalEnumConverterUsesSupportedRuntimePath()
    {
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            var serializer = ValueSerializer.GetSerializerFor(typeof(ExternalChoice));
            await Assert.That(serializer).IsNotNull();
            await Assert.That(serializer!.ConvertFromString("choice:first", null!)).IsEqualTo(ExternalChoice.First);
            await Assert.That(serializer.ConvertToString(ExternalChoice.First, null!)).IsEqualTo("choice:first");
        }
        else
        {
            await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(ExternalChoice))).Throws<InvalidOperationException>();
        }
    }

    /// <summary>Provider metadata added and removed after registration is observed on each lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentProviderAttributesAreObserved()
    {
        XamlValueSerializerRegistry.RegisterValueType(typeof(ProvidedModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProvidedModel))).IsNull();
        var provider = TypeDescriptor.AddAttributes(typeof(ProvidedModel), new ValueSerializerAttribute(typeof(TypeSerializer)));
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProvidedModel))?.GetType()).IsEqualTo(typeof(TypeSerializer));
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProvidedModel));
        }

        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProvidedModel))).IsNull();
    }

    /// <summary>Property metadata takes precedence and registered property types supply fallback attributes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyMetadataAndValueTypeAreUsed()
    {
        TypeDescriptor.RegisterType<PropertyOwner>();
        XamlValueSerializerRegistry.RegisterValueType(typeof(TypeModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        var properties = TypeDescriptor.GetPropertiesFromRegisteredType(typeof(PropertyOwner));
        await Assert.That(ValueSerializer.GetSerializerFor(properties[nameof(PropertyOwner.Direct)]!)?.GetType()).IsEqualTo(typeof(TypeSerializer));
        await Assert.That(ValueSerializer.GetSerializerFor(properties[nameof(PropertyOwner.Inherited)]!)?.GetType()).IsEqualTo(typeof(TypeSerializer));
        await Assert.That(ValueSerializer.GetSerializerFor(properties[nameof(PropertyOwner.Generated)]!)?.GetType().Name).IsEqualTo("PropertyGeneratedSerializer");
        await Assert.That(ValueSerializer.GetSerializerFor(properties[nameof(PropertyOwner.StringNamed)]!)?.GetType().Name).IsEqualTo("PropertyNamedSerializer");
    }

    /// <summary>Unregistered value and serializer types fail clearly in the opt-in mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredTypesFail()
    {
        await Assert.That(static () => ValueSerializer.GetSerializerFor(GetUnregisteredModelType())).Throws<InvalidOperationException>();
        XamlValueSerializerRegistry.RegisterValueType(typeof(UnregisteredSerializerModel));
        var provider = TypeDescriptor.AddAttributes(typeof(UnregisteredSerializerModel), new ValueSerializerAttribute(typeof(UnregisteredSerializer)));
        try
        {
            await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(UnregisteredSerializerModel))).Throws<InvalidOperationException>();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(UnregisteredSerializerModel));
        }
    }

    /// <summary>Registration rejects null rather than creating an unusable entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationRejectsNull()
    {
        await Assert.That(static () => XamlValueSerializerRegistry.RegisterValueType(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlValueSerializerRegistry.RegisterSerializerType(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Invalid and throwing registered constructors retain the discovery error behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorFailuresArePreserved()
    {
        XamlValueSerializerRegistry.RegisterValueType(typeof(NoDefaultModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(NoDefaultSerializer));
        XamlValueSerializerRegistry.RegisterValueType(typeof(ThrowingModel));
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(ThrowingSerializer));
        await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(NoDefaultModel))).Throws<ArgumentException>();
        await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(ThrowingModel))).Throws<InvalidOperationException>();
    }

    /// <summary>Returns a value type through an indirect path that the generator cannot discover.</summary>
    /// <returns>The unregistered value type.</returns>
    private static Type GetUnregisteredModelType() => typeof(UnregisteredModel);

    /// <summary>Type-specified value model.</summary>
    [ValueSerializer(typeof(TypeSerializer))]
    public sealed class TypeModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>String-specified value model.</summary>
    [ValueSerializer("RPF.ValueSerializerAot.Tests.ValueSerializerAotTests+StringSerializer, RPF.Xaml.RegisteredOnly.Tests")]
    public sealed class StringModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Value model whose attributes are supplied by a provider.</summary>
    public sealed class ProvidedModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>An unregistered value model.</summary>
    public sealed class UnregisteredModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Unattributed value type discovered from a direct serializer call.</summary>
    public sealed class DirectPlainModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Value model with an unregistered serializer.</summary>
    public sealed class UnregisteredSerializerModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Model whose registrations are supplied by the source generator.</summary>
    [ValueSerializer(typeof(GeneratedSerializer))]
    public sealed class GeneratedModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Model naming a serializer using the runtime assembly-qualified name format.</summary>
    [ValueSerializer("RPF.ValueSerializerAot.Tests.ValueSerializerAotTests+GeneratedNamedSerializer, RPF.Xaml.RegisteredOnly.Tests, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null")]
    public sealed class GeneratedNamedModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Model with a serializer name that cannot be resolved.</summary>
    [ValueSerializer("Missing.Serializer, MissingSerializerAssembly")]
    public sealed class MissingNamedModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Exposes properties with direct and value-type serializer attributes.</summary>
    public sealed class PropertyOwner
    {
        /// <summary>Gets or sets a property with direct metadata.</summary>
        [ValueSerializer(typeof(TypeSerializer))]
        public UnregisteredModel? Direct { get; set; }

        /// <summary>Gets or sets a property whose value type provides metadata.</summary>
        public TypeModel? Inherited { get; set; }

        /// <summary>Gets or sets a property with a generated serializer registration.</summary>
        [ValueSerializer(typeof(PropertyGeneratedSerializer))]
        public UnregisteredModel? Generated { get; set; }

        /// <summary>Gets or sets a property with a string-valued serializer declaration.</summary>
        [ValueSerializer("RPF.ValueSerializerAot.Tests.ValueSerializerAotTests+PropertyNamedSerializer, RPF.Xaml.RegisteredOnly.Tests")]
        public UnregisteredModel? StringNamed { get; set; }
    }

    /// <summary>Value model naming a serializer without a public default constructor.</summary>
    [ValueSerializer(typeof(NoDefaultSerializer))]
    public sealed class NoDefaultModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Value model naming a serializer whose constructor fails.</summary>
    [ValueSerializer(typeof(ThrowingSerializer))]
    public sealed class ThrowingModel
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Serializer identified by a type.</summary>
    public sealed class TypeSerializer : ValueSerializer;

    /// <summary>Serializer identified by a string.</summary>
    public sealed class StringSerializer : ValueSerializer;

    /// <summary>Serializer deliberately omitted from registration.</summary>
    public sealed class UnregisteredSerializer : ValueSerializer;

    /// <summary>Serializer discovered exclusively through its attribute.</summary>
    public sealed class GeneratedSerializer : ValueSerializer
    {
        /// <summary>Initializes the serializer type only when activation requires it.</summary>
        static GeneratedSerializer() => InitializationProbe.Count++;
    }

    /// <summary>Serializer retained by its string-valued attribute.</summary>
    public sealed class GeneratedNamedSerializer : ValueSerializer
    {
        /// <summary>Records actual activation, not registration.</summary>
        static GeneratedNamedSerializer() => StringInitializationProbe.Count++;
    }

    /// <summary>Serializer registered from a property attribute.</summary>
    public sealed class PropertyGeneratedSerializer : ValueSerializer;

    /// <summary>Serializer retained from a string-valued property attribute.</summary>
    public sealed class PropertyNamedSerializer : ValueSerializer;

    /// <summary>Serializer without a parameterless constructor.</summary>
    /// <param name="value">The required value.</param>
    public sealed class NoDefaultSerializer(int value) : ValueSerializer
    {
        /// <summary>Gets the supplied value.</summary>
        public int Value { get; } = value;
    }

    /// <summary>Serializer with a failing constructor.</summary>
    public sealed class ThrowingSerializer : ValueSerializer
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingSerializer"/> class and fails.</summary>
        public ThrowingSerializer() => throw new InvalidOperationException("serializer constructor");
    }

    /// <summary>Observes whether the generated registration runs a type initializer.</summary>
    private static class InitializationProbe
    {
        /// <summary>Gets or sets the number of serializer initializations.</summary>
        internal static int Count { get; set; }
    }

    /// <summary>Records initialization of the string-named serializer.</summary>
    private static class StringInitializationProbe
    {
        /// <summary>Gets or sets the initialization count.</summary>
        internal static int Count { get; set; }
    }
}
