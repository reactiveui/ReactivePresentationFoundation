// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native range conversion and validation before formatting is applied.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class TextRangeValueConversionParityTests
{
    /// <summary>The explicitly requested whole font size.</summary>
    private const double RequestedSize = 24D;

    /// <summary>The culture-specific requested font size.</summary>
    private const double FractionalSize = 24.5D;

    /// <summary>A numeric value with an incorrect runtime type.</summary>
    private const int InvalidSize = 42;

    /// <summary>The invalid formatting argument name.</summary>
    private const string ValueParameter = "value";

    /// <summary>The size produced by an application-supplied converter.</summary>
    private const double CustomSize = 33D;

    /// <summary>The registered path observes converter providers added and removed after registration.</summary>
    /// <param name="registeredOnly">Whether reflection fallback is disabled for conversion.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UsesCurrentFormattingConverterProvider(bool registeredOnly)
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var previous);
        var run = new Run("abc");
        _ = new FlowDocument(new Paragraph(run));
        var range = new TextRange(run.ContentStart, run.ContentEnd);
        RPF.RuntimeTypeRegistration<double>.RegisterConverter();
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, !registeredOnly);
        try
        {
            var provider = TypeDescriptor.AddAttributes(typeof(double), new TypeConverterAttribute(typeof(CustomSizeConverter)));
            try
            {
                range.ApplyPropertyValue(TextElement.FontSizeProperty, "custom");
                await Assert.That(range.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(CustomSize);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, typeof(double));
                TypeDescriptor.Refresh(typeof(double));
            }

            range.ApplyPropertyValue(TextElement.FontSizeProperty, "24");
            await Assert.That(range.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(RequestedSize);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, hadSwitch ? previous : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Distinct character converters preserve their typed formatting values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConvertsOtherCharacterTypes()
    {
        var run = new Run("abc");
        _ = new FlowDocument(new Paragraph(run));
        var range = new TextRange(run.ContentStart, run.ContentEnd);
        range.ApplyPropertyValue(TextElement.ForegroundProperty, "Red");
        range.ApplyPropertyValue(TextElement.FontFamilyProperty, "Arial");
        range.ApplyPropertyValue(TextElement.FontStyleProperty, "Italic");
        range.ApplyPropertyValue(TextElement.FontStretchProperty, "Condensed");
        range.ApplyPropertyValue(Inline.TextDecorationsProperty, "Underline");
        await Assert.That(((SolidColorBrush)range.GetPropertyValue(TextElement.ForegroundProperty)!).Color).IsEqualTo(Colors.Red);
        await Assert.That(((FontFamily)range.GetPropertyValue(TextElement.FontFamilyProperty)!).Source).IsEqualTo("Arial");
        await Assert.That(range.GetPropertyValue(TextElement.FontStyleProperty)).IsEqualTo(FontStyles.Italic);
        await Assert.That(range.GetPropertyValue(TextElement.FontStretchProperty)).IsEqualTo(FontStretches.Condensed);
        await Assert.That(((TextDecorationCollection)range.GetPropertyValue(Inline.TextDecorationsProperty)!)[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Character strings convert before collapsed range formatting becomes a no-op.</summary>
    /// <param name="collapsed">Whether the range is a caret.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ConvertsCharacterStrings(bool collapsed)
    {
        var run = new Run("abc");
        _ = new FlowDocument(new Paragraph(run));
        var range = new TextRange(run.ContentStart, collapsed ? run.ContentStart : run.ContentEnd);
        var initialSize = run.FontSize;
        var initialWeight = run.FontWeight;
        range.ApplyPropertyValue(TextElement.FontSizeProperty, "24");
        range.ApplyPropertyValue(TextElement.FontWeightProperty, "Bold");
        await Assert.That(range.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(collapsed ? initialSize : RequestedSize);
        await Assert.That(range.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(collapsed ? initialWeight : FontWeights.Bold);
    }

    /// <summary>Paragraph strings convert for both carets and selections.</summary>
    /// <param name="collapsed">Whether the range is a caret.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ConvertsParagraphStrings(bool collapsed)
    {
        var run = new Run("abc");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var range = new TextRange(run.ContentStart, collapsed ? run.ContentStart : run.ContentEnd);
        range.ApplyPropertyValue(Block.TextAlignmentProperty, "Center");
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(range.GetPropertyValue(Block.TextAlignmentProperty)).IsEqualTo(TextAlignment.Center);
    }

    /// <summary>Converters retain their exception contracts and do not mutate failed ranges.</summary>
    /// <param name="collapsed">Whether the range is a caret.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ValidatesBeforeMutation(bool collapsed)
    {
        var run = new Run("abc");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var range = new TextRange(run.ContentStart, collapsed ? run.ContentStart : run.ContentEnd);
        var changed = 0;
        range.Changed += (_, _) => changed++;
        var unsupported = await Assert.That(() => range.ApplyPropertyValue(Run.TextProperty, "bad")).Throws<ArgumentException>();
        var size = await Assert.That(() => range.ApplyPropertyValue(TextElement.FontSizeProperty, "12pt")).Throws<ArgumentException>();
        _ = await Assert.That(() => range.ApplyPropertyValue(TextElement.FontWeightProperty, "bad")).Throws<FormatException>();
        var alignment = await Assert.That(() => range.ApplyPropertyValue(Block.TextAlignmentProperty, "bad")).Throws<FormatException>();
        var invalidAlignment = await Assert.That(() => range.ApplyPropertyValue(Block.TextAlignmentProperty, "999")).Throws<ArgumentException>();
        var typed = await Assert.That(() => range.ApplyPropertyValue(TextElement.FontSizeProperty, InvalidSize)).Throws<ArgumentException>();
        var missing = await Assert.That(() => range.ApplyPropertyValue(null!, "bad")).Throws<ArgumentNullException>();
        await Assert.That(unsupported!.ParamName).IsNull();
        await Assert.That(size!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(size.InnerException).IsTypeOf<FormatException>();
        await Assert.That(alignment!.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(invalidAlignment!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(typed!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(missing!.ParamName).IsEqualTo("formattingProperty");
        await Assert.That(changed).IsEqualTo(0);
        await Assert.That(run.Text).IsEqualTo("abc");
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(run);
    }

    /// <summary>Numeric string conversion follows the caller's current culture.</summary>
    /// <param name="collapsed">Whether the range is a caret.</param>
    /// <param name="registeredOnly">Whether reflection fallback is disabled for conversion.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(false, true)]
    public async Task UsesCurrentCulture(bool collapsed, bool registeredOnly)
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var previous);
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var run = new Run("abc");
            _ = new FlowDocument(new Paragraph(run));
            var range = new TextRange(run.ContentStart, collapsed ? run.ContentStart : run.ContentEnd);
            var initial = run.FontSize;
            RPF.RuntimeTypeRegistration<double>.RegisterConverter();
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, !registeredOnly);
            range.ApplyPropertyValue(TextElement.FontSizeProperty, "24,5");
            await Assert.That(range.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(collapsed ? initial : FractionalSize);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, hadSwitch ? previous : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>Provides a distinct formatting conversion for the provider replacement test.</summary>
    public sealed class CustomSizeConverter : DoubleConverter
    {
        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is "custom" ? CustomSize : base.ConvertFrom(context, culture, value);
    }
}
