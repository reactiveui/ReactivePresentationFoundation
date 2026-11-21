// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Validation.XamlAttributeTypeNameManaged;

/// <summary>Checks XAML type and member metadata against registered and default lookup.</summary>
public sealed class AttributeLookupTests
{
    /// <summary>The assembly-qualified converter used by the metadata fixtures.</summary>
    private const string ConverterName = "RPF.Validation.XamlAttributeTypeNameManaged.AttributeLookupTests+ProbeConverter, XamlAttributeTypeNameManaged";

    /// <summary>The intentionally unresolved converter name.</summary>
    private const string MissingName = "RPF.Validation.MissingConverter, XamlAttributeTypeNameManaged";

    /// <summary>The assembly-qualified deferred loader used by the metadata fixtures.</summary>
    private const string LoaderName = "RPF.Validation.XamlAttributeTypeNameManaged.AttributeLookupTests+ProbeLoader, XamlAttributeTypeNameManaged";

    /// <summary>Type and member string attributes resolve through their respective lookup contexts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypeAndMemberAttributesResolveRegisteredNames()
    {
        XamlAttributeTypeNameRegistry.Register(ConverterName, typeof(Attributed).Assembly, typeof(ProbeConverter));
        XamlAttributeTypeNameRegistry.Register(ConverterName, null, typeof(ProbeConverter));
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(Attributed));
        await Assert.That(type.TypeConverter.ConverterType).IsEqualTo(typeof(ProbeConverter));
        await Assert.That(type.GetMember(nameof(Attributed.Value)).TypeConverter.ConverterType).IsEqualTo(typeof(ProbeConverter));
    }

    /// <summary>A deliberate miss retains the distinct type and member failure behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnresolvedNamesKeepTypeAndMemberBehavior()
    {
        XamlAttributeTypeNameRegistry.Register(MissingName, typeof(Missing).Assembly, null);
        XamlAttributeTypeNameRegistry.Register(MissingName, null, null);
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(Missing));
        await Assert.That(type.TypeConverter).IsNull();
        await Assert.That(() => type.GetMember(nameof(Missing.Value)).TypeConverter).Throws<XamlSchemaException>();
    }

    /// <summary>Type and member deferred-loader attributes resolve their string names.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeferredLoaderAttributesResolveNames()
    {
        XamlAttributeTypeNameRegistry.Register(LoaderName, typeof(Deferred).Assembly, typeof(ProbeLoader));
        XamlAttributeTypeNameRegistry.Register(LoaderName, null, typeof(ProbeLoader));
        var type = new XamlSchemaContext().GetXamlType(typeof(Deferred));
        await Assert.That(type.DeferringLoader.ConverterType).IsEqualTo(typeof(ProbeLoader));
        await Assert.That(type.GetMember(nameof(Deferred.Value)).DeferringLoader.ConverterType).IsEqualTo(typeof(ProbeLoader));
    }

    /// <summary>Default reflection does not request a fallback assembly after a global resolution succeeds.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultLookupKeepsUnderlyingTypeLazy()
    {
        if (!XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled)
        {
            return;
        }

        var type = new LazyType(new XamlSchemaContext());
        await Assert.That(type.ResolveConverter().ConverterType).IsEqualTo(typeof(ProbeConverter));
    }

    /// <summary>A converter used to observe attribute resolution.</summary>
    public sealed class ProbeConverter : TypeConverter;

    /// <summary>A deferred loader used to observe attribute resolution.</summary>
    public sealed class ProbeLoader : XamlDeferringLoader
    {
        /// <inheritdoc />
        public override object Load(XamlReader xamlReader, IServiceProvider serviceProvider) => throw new NotSupportedException();

        /// <inheritdoc />
        public override XamlReader Save(object value, IServiceProvider serviceProvider) => throw new NotSupportedException();
    }

    /// <summary>A type and member with string-based deferred-loader metadata.</summary>
    [XamlDeferLoad(LoaderName, "System.String")]
    public sealed class Deferred
    {
        /// <summary>Gets or sets the deferred value.</summary>
        [XamlDeferLoad(LoaderName, "System.String")]
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A type and member whose metadata both name the converter.</summary>
    [TypeConverter(ConverterName)]
    public sealed class Attributed
    {
        /// <summary>Gets or sets the attributed value.</summary>
        [TypeConverter(ConverterName)]
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A type and member whose converter names cannot be resolved.</summary>
    [TypeConverter(MissingName)]
    public sealed class Missing
    {
        /// <summary>Gets or sets the attributed value.</summary>
        [TypeConverter(MissingName)]
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Provides a converter attribute while rejecting an unnecessary underlying-type lookup.</summary>
    /// <param name="schema">The schema context.</param>
    private sealed class LazyType(XamlSchemaContext schema) : XamlType("Lazy", [], schema)
    {
        /// <summary>Exercises the lookup directly without the public property's unknown-type check.</summary>
        /// <returns>The resolved converter.</returns>
        public XamlValueConverter<TypeConverter> ResolveConverter() => LookupTypeConverter();

        /// <inheritdoc />
        protected override Type LookupUnderlyingType() => throw new InvalidOperationException("The underlying type was requested.");

        /// <inheritdoc />
        protected override ICustomAttributeProvider LookupCustomAttributeProvider() => new AttributeProvider();
    }

    /// <summary>Returns an attribute whose type name is globally resolvable.</summary>
    private sealed class AttributeProvider : ICustomAttributeProvider
    {
        /// <inheritdoc />
        public object[] GetCustomAttributes(bool inherit) => [new TypeConverterAttribute(typeof(ProbeConverter))];

        /// <inheritdoc />
        public object[] GetCustomAttributes(Type attributeType, bool inherit) =>
            attributeType == typeof(TypeConverterAttribute) ? [new TypeConverterAttribute(typeof(ProbeConverter))] : [];

        /// <inheritdoc />
        public bool IsDefined(Type attributeType, bool inherit) => attributeType == typeof(TypeConverterAttribute);
    }
}
