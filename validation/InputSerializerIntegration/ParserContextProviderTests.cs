// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;
using System.Xml;

namespace RPF.Validation;

/// <summary>Checks that XML whitespace conversion observes current type providers.</summary>
[NotInParallel]
public sealed class ParserContextProviderTests
{
    /// <summary>Both conversion directions use the late provider, then return to the default after removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlWhitespaceUsesCurrentConverter()
    {
        var source = new XmlParserContext(null, null, null, XmlSpace.Preserve);
        var before = new ParserContext(source);
        await Assert.That(before.XmlSpace).IsEqualTo("Preserve");
        before.XmlSpace = string.Empty;
        await Assert.That(ParserContext.ToXmlParserContext(before).XmlSpace).IsEqualTo(XmlSpace.None);
        var converter = new ProbeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, typeof(XmlSpace));
        try
        {
            var context = new ParserContext(source);
            await Assert.That(context.XmlSpace).IsEqualTo("custom space");
            await Assert.That(converter.Culture?.Name).IsEqualTo("en-US");
            await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.Default);
            await Assert.That(converter.Culture?.Name).IsEqualTo("en-US");
            context.XmlSpace = "invalid";
            await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.None);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(XmlSpace));
        }

        await Assert.That(new ParserContext(source).XmlSpace).IsEqualTo("Preserve");
    }

    /// <summary>Supplies the converter for ordinary and registered TypeDescriptor queries.</summary>
    /// <param name="converter">The test converter.</param>
    private sealed class ProbeProvider(TypeConverter converter) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllMethods | DynamicallyAccessedMemberTypes.AllNestedTypes |
                DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType,
            object? instance) => GetTypeDescriptorFromRegisteredType(objectType, instance);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Exposes the selected converter from both descriptor APIs.</summary>
    /// <param name="converter">The test converter.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }

    /// <summary>Returns custom whitespace values and records the requested culture.</summary>
    private sealed class ProbeConverter : TypeConverter
    {
        /// <summary>Gets the most recent conversion culture.</summary>
        internal CultureInfo? Culture { get; private set; }

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Culture = culture;
            return value is "invalid" ? throw new FormatException() : XmlSpace.Default;
        }

        /// <inheritdoc/>
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            Culture = culture;
            return "custom space";
        }
    }
}
