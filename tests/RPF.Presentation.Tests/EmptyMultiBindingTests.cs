// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks aggregate bindings with no child expressions against native WPF.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class EmptyMultiBindingTests
{
    /// <summary>Checks a format-only aggregate can attach without children and uses its fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyFormattedAggregateUsesFallback()
    {
        var target = new TextBlock();
        var binding = new MultiBinding { StringFormat = "{0}", FallbackValue = "fallback" };
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);

        await Assert.That(expression.BindingExpressions).Count().IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo("fallback");
    }

    /// <summary>Checks a converter receives an empty value array for a childless aggregate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyConvertedAggregateCallsConverter()
    {
        var target = new TextBlock();
        var binding = new MultiBinding { Converter = new EmptyConverter() };
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);

        await Assert.That(expression.BindingExpressions).Count().IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo("empty");
    }

    /// <summary>Returns a marker when an aggregate has no child values.</summary>
    private sealed class EmptyConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
            values.Length == 0 ? "empty" : "unexpected";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
