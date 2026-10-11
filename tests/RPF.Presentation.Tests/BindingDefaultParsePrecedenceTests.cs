// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Exercises static Parse precedence through actual binding dependency-property targets.</summary>
public sealed class BindingDefaultParsePrecedenceTests
{
    /// <summary>Uses Parse(string) before the target's string TypeConverter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForwardBindingPrefersStringParseOverTypeConverter()
    {
        var source = new TextModel { Text = "alpha" };
        var target = new ParseTarget();
        using var binding = target.SetBinding(ParseTarget.SimpleProperty, new Binding(nameof(TextModel.Text)) { Source = source });

        await Assert.That(target.Simple!.Text).IsEqualTo("parse:alpha");
        await Assert.That(binding.ValidationError).IsNull();
    }

    /// <summary>Uses the richest Parse overload with NumberStyles.Any and the binding culture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForwardBindingPrefersStylesParseAndPassesBindingCulture()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var source = new TextModel { Text = "1,5" };
        var target = new ParseTarget();
        using var binding = target.SetBinding(ParseTarget.CulturedProperty, new Binding(nameof(TextModel.Text))
        {
            Source = source,
            ConverterCulture = culture,
        });

        var converted = target.Cultured!;
        await Assert.That(converted.Text).IsEqualTo("styles:fr-FR:1,5");
        await Assert.That(converted.Styles).IsEqualTo(NumberStyles.Any);
        await Assert.That(converted.Provider).IsSameReferenceAs(culture);
        await Assert.That(binding.ValidationError).IsNull();
    }

    /// <summary>A Parse invocation failure falls back to ConvertFrom without trying a shorter Parse overload.</summary>
    /// <param name="text">The input selecting the parser exception.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("format-error")]
    [Arguments("operation-error")]
    public async Task ForwardBindingFallsBackToTypeConverterWhenParseThrows(string text)
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var source = new TextModel { Text = text };
        var target = new ParseTarget();
        using var binding = target.SetBinding(ParseTarget.CulturedProperty, new Binding(nameof(TextModel.Text))
        {
            Source = source,
            ConverterCulture = culture,
            FallbackValue = new CulturedValue("binding-fallback"),
        });

        await Assert.That(target.Cultured!.Text).IsEqualTo($"converter:fr-FR:{text}");
        await Assert.That(binding.ValidationError).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Uses TypeConverter when no applicable Parse method exists on the custom target type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForwardBindingUsesTypeConverterWhenTargetHasNoParse()
    {
        var source = new TextModel { Text = "alpha" };
        var target = new ParseTarget();
        using var binding = target.SetBinding(ParseTarget.UnparsedProperty, new Binding(nameof(TextModel.Text)) { Source = source });

        await Assert.That(target.Unparsed!.Text).IsEqualTo("converter:alpha");
    }

    /// <summary>Retains the primitive forward ChangeType rejection and reverse Parse acceptance of grouped integers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PrimitiveForwardStillUsesChangeTypeAndReverseStillUsesParse()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        const int initialNumber = 17;
        const int expectedParsedNumber = 1234;
        var source = new TextModel { Text = "1,234", Number = initialNumber };
        var forward = new ParseTarget();
        var reverse = new TextBox();
        using var forwardBinding = forward.SetBinding(ParseTarget.NumberProperty, new Binding(nameof(TextModel.Text))
        {
            Source = source,
            ConverterCulture = culture,
            FallbackValue = -1,
        });
        using var reverseBinding = reverse.SetBinding(TextBox.TextProperty, new Binding(nameof(TextModel.Number))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ConverterCulture = culture,
        });

        reverse.Text = source.Text;
        reverseBinding.UpdateSource();

        await Assert.That(forward.Number).IsEqualTo(-1);
        await Assert.That(source.Number).IsEqualTo(expectedParsedNumber);
        await Assert.That(reverseBinding.ValidationError).IsNull();
    }

    /// <summary>A custom type whose parser and converter produce distinguishable values.</summary>
    [TypeConverter(typeof(SimpleValueConverter))]
    public sealed class SimpleValue
    {
        /// <summary>Initializes a new instance of the <see cref="SimpleValue"/> class.</summary>
        /// <param name="text">The conversion result.</param>
        public SimpleValue(string text) => Text = text;

        /// <summary>Gets the conversion result.</summary>
        public string Text { get; }

        /// <summary>Parses the text using the simplest genuine WPF signature.</summary>
        /// <param name="text">The input text.</param>
        /// <returns>The distinctive parser result.</returns>
        public static SimpleValue Parse(string text) => new($"parse:{text}");
    }

    /// <summary>Converts strings into distinguishable simple values.</summary>
    public sealed class SimpleValueConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            new SimpleValue($"converter:{value}");
    }

    /// <summary>A custom type exposing all three genuine WPF Parse signatures.</summary>
    [TypeConverter(typeof(CulturedValueConverter))]
    public sealed class CulturedValue
    {
        /// <summary>Initializes a new instance of the <see cref="CulturedValue"/> class.</summary>
        /// <param name="text">The conversion result.</param>
        public CulturedValue(string text) => Text = text;

        /// <summary>Gets the conversion result.</summary>
        public string Text { get; }

        /// <summary>Gets the parser's number styles.</summary>
        public NumberStyles Styles { get; private init; }

        /// <summary>Gets the parser's culture provider.</summary>
        public IFormatProvider? Provider { get; private init; }

        /// <summary>Parses using the preferred styles and culture overload, or raises an invocation failure.</summary>
        /// <param name="text">The input text.</param>
        /// <param name="styles">The requested number styles.</param>
        /// <param name="provider">The binding culture.</param>
        /// <returns>The distinctive parser result.</returns>
        public static CulturedValue Parse(string text, NumberStyles styles, IFormatProvider provider)
        {
            if (text == "format-error")
            {
                throw new FormatException("Parse rejected the text.");
            }

            if (text == "operation-error")
            {
                throw new InvalidOperationException("Parse rejected the operation.");
            }

            return new($"styles:{((CultureInfo)provider).Name}:{text}") { Styles = styles, Provider = provider };
        }

        /// <summary>Provides a shorter overload which must not run when the styles overload exists.</summary>
        /// <param name="text">The input text.</param>
        /// <param name="provider">The binding culture.</param>
        /// <returns>A distinctive lower-priority result.</returns>
        public static CulturedValue Parse(string text, IFormatProvider provider) => new($"provider:{provider}:{text}");

        /// <summary>Provides the shortest overload which must not run when a culture overload exists.</summary>
        /// <param name="text">The input text.</param>
        /// <returns>A distinctive lower-priority result.</returns>
        public static CulturedValue Parse(string text) => new($"short:{text}");
    }

    /// <summary>Converts strings with the binding culture after a parser failure.</summary>
    public sealed class CulturedValueConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            new CulturedValue($"converter:{culture!.Name}:{value}");
    }

    /// <summary>A custom type that deliberately has no static Parse method.</summary>
    [TypeConverter(typeof(UnparsedValueConverter))]
    public sealed class UnparsedValue
    {
        /// <summary>Initializes a new instance of the <see cref="UnparsedValue"/> class.</summary>
        /// <param name="text">The conversion result.</param>
        public UnparsedValue(string text) => Text = text;

        /// <summary>Gets the conversion result.</summary>
        public string Text { get; }
    }

    /// <summary>Converts strings when the target type has no Parse method.</summary>
    public sealed class UnparsedValueConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            new UnparsedValue($"converter:{value}");
    }

    /// <summary>Provides binding source properties.</summary>
    private sealed class TextModel
    {
        /// <summary>Gets or sets the string source.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the reverse-conversion target.</summary>
        public int Number { get; set; }
    }

    /// <summary>Provides genuine typed dependency-property targets for binding conversion.</summary>
    private sealed class ParseTarget : FrameworkElement
    {
        /// <summary>Identifies the simple parser target.</summary>
        internal static readonly DependencyProperty SimpleProperty = DependencyProperty.Register(
            nameof(Simple),
            typeof(SimpleValue),
            typeof(ParseTarget),
            new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>Identifies the culture-aware parser target.</summary>
        internal static readonly DependencyProperty CulturedProperty = DependencyProperty.Register(
            nameof(Cultured),
            typeof(CulturedValue),
            typeof(ParseTarget),
            new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>Identifies the converter-only target.</summary>
        internal static readonly DependencyProperty UnparsedProperty = DependencyProperty.Register(
            nameof(Unparsed),
            typeof(UnparsedValue),
            typeof(ParseTarget),
            new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>Identifies the primitive target.</summary>
        internal static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
            nameof(Number),
            typeof(int),
            typeof(ParseTarget),
            new FrameworkPropertyMetadata(0));

        /// <summary>Gets the simple parser result.</summary>
        internal SimpleValue? Simple => (SimpleValue?)GetValue(SimpleProperty);

        /// <summary>Gets the culture-aware parser result.</summary>
        internal CulturedValue? Cultured => (CulturedValue?)GetValue(CulturedProperty);

        /// <summary>Gets the converter-only result.</summary>
        internal UnparsedValue? Unparsed => (UnparsedValue?)GetValue(UnparsedProperty);

        /// <summary>Gets the primitive conversion result.</summary>
        internal int Number => (int)GetValue(NumberProperty)!;
    }
}
