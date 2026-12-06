// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks how aggregate bindings treat UnsetValue and DoNothing in their children and without a converter, against WPF 11.0.0.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class MultiBindingSentinelParityTests
{
    /// <summary>The aggregate fallback value.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The child fallback value.</summary>
    private const string ChildFallbackText = "child-fallback";

    /// <summary>The first source text.</summary>
    private const string FirstText = "first";

    /// <summary>The text a child converter turns into DoNothing.</summary>
    private const string SkipText = "skip";

    /// <summary>The second source text.</summary>
    private const string SecondText = "second";

    /// <summary>The composite format of a child value.</summary>
    private const string SingleFormat = "{0}";

    /// <summary>A child converter that returns DoNothing keeps the value the child had before, and the aggregate converter sees that value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildDoNothingKeepsThePreviousChildValue()
    {
        var skipped = new Source { Text = FirstText };
        var other = new Source { Text = SecondText };
        var converter = new CollectingConverter();
        var target = new TextBlock();
        _ = Attach(target, converter, ChildBinding(skipped, ChildFallbackText), ChildBinding(other, ChildFallbackText));
        var initial = converter.LastValues[0];

        skipped.Text = SkipText;
        other.Text = ChildFallbackText;

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(converter.LastValues[0]).IsEqualTo(FirstText);
        await Assert.That(converter.LastValues[1]).IsEqualTo(ChildFallbackText);
        await Assert.That(target.Text).IsEqualTo(FirstText);
    }

    /// <summary>A child that has never produced a value offers its fallback value, or UnsetValue without one, when its converter returns DoNothing.</summary>
    /// <param name="fallback">Whether the child declares a fallback value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildDoNothingBeforeAnyValueOffersFallbackOrUnsetValue(bool fallback)
    {
        var source = new Source { Text = SkipText };
        var converter = new CollectingConverter();
        var target = new TextBlock();
        _ = Attach(target, converter, ChildBinding(source, fallback ? ChildFallbackText : DependencyProperty.UnsetValue));

        if (fallback)
        {
            await Assert.That(converter.LastValues[0]).IsEqualTo(ChildFallbackText);
        }
        else
        {
            await Assert.That(converter.LastValues[0]).IsSameReferenceAs(DependencyProperty.UnsetValue);
        }
    }

    /// <summary>A format without a converter cannot be applied to a target that is not a string, so nothing is transferred.</summary>
    /// <param name="fallback">Whether the aggregate declares a fallback value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FormatWithoutConverterTransfersNothingToANonStringTarget(bool fallback)
    {
        var target = new TextBlock();
        var definition = new MultiBinding { StringFormat = SingleFormat };
        definition.Bindings.Add(new Binding(nameof(Source.Text)) { Source = new Source { Text = FirstText } });
        if (fallback)
        {
            definition.FallbackValue = FallbackText;
        }

        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, FrameworkElement.TagProperty, definition);

        await Assert.That(target.Tag).IsEqualTo(fallback ? FallbackText : null);
        await Assert.That(expression.Status).IsEqualTo(fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError);
    }

    /// <summary>A format without a converter is applied to a string target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormatWithoutConverterIsAppliedToAStringTarget()
    {
        var target = new TextBlock();
        var definition = new MultiBinding { StringFormat = SingleFormat };
        definition.Bindings.Add(new Binding(nameof(Source.Text)) { Source = new Source { Text = FirstText } });
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);

        await Assert.That(target.Text).IsEqualTo(FirstText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Creates a child that turns the skip text into DoNothing and uppercases nothing else.</summary>
    /// <param name="source">The child source.</param>
    /// <param name="fallback">The child fallback value.</param>
    /// <returns>The child binding.</returns>
    private static Binding ChildBinding(Source source, object fallback) => new(nameof(Source.Text))
    {
        Source = source,
        Converter = new SkippingConverter(),
        FallbackValue = fallback,
    };

    /// <summary>Attaches an aggregate whose children are the given bindings.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="converter">The aggregate converter.</param>
    /// <param name="children">The child bindings.</param>
    /// <returns>The retained expression.</returns>
    private static BindingExpressionBase Attach(DependencyObject target, IMultiValueConverter converter, params Binding[] children)
    {
        var definition = new MultiBinding { Converter = converter };
        foreach (var child in children)
        {
            definition.Bindings.Add(child);
        }

        return BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
    }

    /// <summary>Supplies one notifying text member.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the text.</summary>
        public string? Text
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        }
    }

    /// <summary>Returns DoNothing for the skip text and the value unchanged otherwise.</summary>
    private sealed class SkippingConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            Equals(value, SkipText) ? Binding.DoNothing : value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
    }

    /// <summary>Remembers the child values of the latest conversion and returns the first one.</summary>
    private sealed class CollectingConverter : IMultiValueConverter
    {
        /// <summary>Gets the values of the latest conversion.</summary>
        public object[] LastValues { get; private set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            LastValues = [.. values];
            return values[0] is string text ? text : string.Empty;
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
