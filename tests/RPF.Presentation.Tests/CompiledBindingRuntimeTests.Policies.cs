// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks converter and rejection policies on actual compiled expression transfers.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>The numeric fallback and null-replacement value.</summary>
    private const double ExpectedWidth = 12.5;

    /// <summary>Checks textual fallback and target-null policies convert to the target scalar type.</summary>
    /// <param name="useConverter">Whether a converter requests the fallback sentinel.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NumericTargetsConvertFallbackAndNullReplacement(bool useConverter)
    {
        var source = new Model { Text = "invalid" };
        var target = new Border { DataContext = source };
        var definition = CreateDefinition();
        definition.FallbackValue = "12.5";
        definition.TargetNullValue = "12.5";
        definition.ConverterCulture = CultureInfo.InvariantCulture;
        if (useConverter)
        {
            definition.Converter = new PolicyConverter { Forward = DependencyProperty.UnsetValue };
        }

        using var expression = target.SetBinding(FrameworkElement.WidthProperty, definition);
        var fallback = target.Width;
        definition.Converter = null;
        source.Text = null;
        var nullReplacement = target.Width;
        await Assert.That(fallback).IsEqualTo(ExpectedWidth);
        await Assert.That(nullReplacement).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Checks converters may decline a transfer or request fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterSentinelsPreserveTargetOrSelectFallback()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { Text = ReplacementText, DataContext = source };
        var converter = new PolicyConverter { Forward = Binding.DoNothing };
        var definition = CreateDefinition();
        definition.Converter = converter;
        definition.FallbackValue = FallbackText;
        definition.TargetNullValue = NullText;
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var declined = target.Text;
        converter.Forward = DependencyProperty.UnsetValue;
        source.Text = ChangedText;
        var fallback = target.Text;
        converter.Forward = null;
        source.Text = ReplacementText;
        var nullValue = target.Text;
        await Assert.That(declined).IsEqualTo(ReplacementText);
        await Assert.That(fallback).IsEqualTo(FallbackText);
        await Assert.That(nullValue).IsEqualTo(NullText);
    }

    /// <summary>Checks a reverse converter declining the edit leaves the source and dirty state intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReverseConverterSentinelDoesNotCommitEdit()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBox { DataContext = source };
        var definition = CreateDefinition();
        definition.Converter = new PolicyConverter { Forward = InitialText, Backward = Binding.DoNothing };
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        target.Text = ChangedText;
        expression.UpdateSource();
        var sourceValue = source.Text;
        var targetValue = target.Text;
        var dirty = expression.IsDirty;
        await Assert.That(sourceValue).IsEqualTo(InitialText);
        await Assert.That(targetValue).IsEqualTo(ChangedText);
        await Assert.That(dirty).IsTrue();
    }

    /// <summary>Checks unavailable nested writers do not clear pending edits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableIntermediateWriterDoesNotCommitEdit()
    {
        var source = new Model();
        var target = new TextBox { DataContext = source };
        using var expression = target.SetBinding(TextBox.TextProperty, CreateNestedDefinition());
        target.Text = ChangedText;
        expression.UpdateSource();
        var dirty = expression.IsDirty;
        var value = target.Text;
        await Assert.That(dirty).IsTrue();
        await Assert.That(value).IsEqualTo(ChangedText);
        await Assert.That(source.Child).IsNull();
    }

    /// <summary>Checks an invalid scalar edit leaves its source intact and remains dirty.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidNumericEditRemainsPending()
    {
        var source = new Model { Number = InitialNumber };
        var target = new TextBox { DataContext = source };
        var definition = RPF.CompiledBindings.CompiledBinding.Create<Model, decimal>(
            static root => new(root.Number),
            static (root, value) =>
            {
                root.Number = value;
                return true;
            },
            null);
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        target.Text = "invalid";
        expression.UpdateSource();
        var dirty = expression.IsDirty;
        var value = source.Number;
        await Assert.That(dirty).IsTrue();
        await Assert.That(value).IsEqualTo(InitialNumber);
    }

    /// <summary>Checks an explicit null source does not fall back to the inherited context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitNullSourceRemainsUnavailable()
    {
        var target = new TextBlock { DataContext = new Model { Text = InitialText } };
        var definition = CreateDefinition();
        definition.Source = null;
        definition.FallbackValue = FallbackText;
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var value = target.Text;
        await Assert.That(value).IsEqualTo(FallbackText);
    }

    /// <summary>Supplies controlled converter and reverse-converter results.</summary>
    private sealed class PolicyConverter : IValueConverter
    {
        /// <summary>Gets or sets the forward converter result.</summary>
        public object? Forward { get; set; }

        /// <summary>Gets or sets the reverse converter result.</summary>
        public object? Backward { get; set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Forward!;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Backward!;
    }
}
