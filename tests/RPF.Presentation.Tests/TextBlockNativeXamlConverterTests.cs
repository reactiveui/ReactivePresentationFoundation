// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using System.Xaml;
using System.Xaml.Schema;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical line-height conversion and explicitly overridden custom member conversion.</summary>
public sealed class TextBlockNativeXamlConverterTests
{
    /// <summary>The device-independent height of eighteen typographic points.</summary>
    private const double ConvertedHeight = 24;

    /// <summary>Preserves length conversion on each framework instance-property owner.</summary>
    /// <param name="owner">The type exposing the instance property.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlock))]
    [Arguments(typeof(Paragraph))]
    [Arguments(typeof(FlowDocument))]
    public async Task FrameworkLineHeightMembersExposeLengthConversion(Type owner)
    {
        XamlMember member = WpfXamlReader.GetWpfSchemaContext().GetXamlType(owner).GetMember(nameof(TextBlock.LineHeight));
        await AssertLengthConversion(member);
    }

    /// <summary>Preserves length conversion for canonical attached accessors.</summary>
    /// <param name="owner">The type exposing the attached accessor.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlock))]
    [Arguments(typeof(Block))]
    public async Task FrameworkAttachedLineHeightMembersExposeLengthConversion(Type owner)
    {
        XamlMember member = WpfXamlReader.GetWpfSchemaContext().GetXamlType(owner).GetAttachableMember(nameof(TextBlock.LineHeight));
        await AssertLengthConversion(member);
    }

    /// <summary>Honors an explicit converter on a hidden custom line-height property during object writing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitCustomMemberConverterIsPreserved()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType type = schema.GetXamlType(typeof(CustomConvertedTextBlock));
        XamlMember member = type.GetMember(nameof(TextBlock.LineHeight));

        await Assert.That(member.TypeConverter.ConverterType).IsEqualTo(typeof(CustomLineHeightConverter));
        await Assert.That(member.TypeConverter.ConverterInstance.ConvertFromInvariantString(CustomLineHeightConverter.Token))
            .IsEqualTo(CustomLineHeightConverter.Height);

        using XamlObjectWriter writer = new(schema);
        writer.WriteStartObject(type);
        writer.WriteStartMember(member);
        writer.WriteValue(CustomLineHeightConverter.Token);
        writer.WriteEndMember();
        writer.WriteEndObject();

        await Assert.That(writer.Result).IsTypeOf<CustomConvertedTextBlock>();
        await Assert.That(((CustomConvertedTextBlock)writer.Result).LineHeight).IsEqualTo(CustomLineHeightConverter.Height);
    }

    /// <summary>Preserves an explicitly numeric custom converter even when it matches a trimmed framework fallback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitCustomDoubleConverterIsNotReplacedByLengthConverter()
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(CustomNumericTextBlock));
        XamlMember member = type.GetMember(nameof(TextBlock.LineHeight));

        await Assert.That(member.TypeConverter.ConverterType).IsEqualTo(typeof(DoubleConverter));
        await Assert.That(member.TypeConverter.ConverterInstance).IsTypeOf<DoubleConverter>();
        await Assert.That(member.TypeConverter.ConverterInstance.ConvertFromInvariantString("24")).IsEqualTo(ConvertedHeight);
    }

    /// <summary>Checks observable length conversion and stable converter caching.</summary>
    /// <param name="member">The schema member to inspect.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertLengthConversion(XamlMember member)
    {
        XamlValueConverter<TypeConverter> descriptor = member.TypeConverter;
        TypeConverter converter = descriptor.ConverterInstance;

        await Assert.That(descriptor.ConverterType).IsEqualTo(typeof(LengthConverter));
        await Assert.That(converter).IsTypeOf<LengthConverter>();
        await Assert.That(double.IsNaN((double)converter.ConvertFromInvariantString("Auto")!)).IsTrue();
        await Assert.That(converter.ConvertFromInvariantString("18pt")).IsEqualTo(ConvertedHeight);
        await Assert.That(member.TypeConverter).IsSameReferenceAs(descriptor);
        await Assert.That(descriptor.ConverterInstance).IsSameReferenceAs(converter);
    }

    /// <summary>A custom type with an explicitly converted wrapper for the inherited dependency property.</summary>
    public sealed class CustomConvertedTextBlock : TextBlock
    {
        /// <summary>Gets or sets the line height using a custom text conversion contract.</summary>
        [TypeConverter(typeof(CustomLineHeightConverter))]
        public new double LineHeight { get => base.LineHeight; set => base.LineHeight = value; }
    }

    /// <summary>A custom type explicitly opting into numeric conversion for its dependency-property wrapper.</summary>
    public sealed class CustomNumericTextBlock : TextBlock
    {
        /// <summary>Gets or sets the line height using an explicit numeric converter.</summary>
        [TypeConverter(typeof(DoubleConverter))]
        public new double LineHeight { get => base.LineHeight; set => base.LineHeight = value; }
    }

    /// <summary>A custom length converter whose token must survive canonical member optimizations.</summary>
    public sealed class CustomLineHeightConverter : LengthConverter
    {
        /// <summary>The custom source token.</summary>
        internal const string Token = "custom-line-height";

        /// <summary>The custom token's positive line height.</summary>
        internal const double Height = 39;

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? typeDescriptorContext, CultureInfo? cultureInfo, object source) =>
            source is string text && text == Token ? Height : base.ConvertFrom(typeDescriptorContext, cultureInfo, source);
    }
}
