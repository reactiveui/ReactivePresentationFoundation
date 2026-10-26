// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks consumers which distinguish local expressions from their accepted producer values.</summary>
[NotInParallel]
public sealed class BindingLocalValueConsumerTests
{
    /// <summary>The independently requested baseline.</summary>
    private const double RequestedBaseline = 7;

    /// <summary>Native baseline serialization rejects an expression instead of treating it as a scalar.</summary>
    /// <param name="baseline">The bound scalar, which does not replace the expression's local identity.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(RequestedBaseline)]
    public async Task BaselineSerializationMatchesNativeExpressionCast(double baseline)
    {
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.BaselineOffsetProperty, new Binding { Source = baseline });

        await Assert.That(() => target.ShouldSerializeBaselineOffset()).Throws<InvalidCastException>();
    }

    /// <summary>A local text binding is serialized independently of its current string result.</summary>
    /// <param name="text">The bound string result.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments((string?)null)]
    [Arguments("")]
    [Arguments("bound")]
    public async Task TextSerializationRetainsLocalBinding(string? text)
    {
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding { Source = text });
        var serialize = target.ShouldSerializeText();

        await Assert.That(serialize).IsTrue();
    }

    /// <summary>A style binding's stable expression identity cannot retain an obsolete implicit resource selection.</summary>
    /// <returns>The asynchronous assertions after owner-thread observations.</returns>
    [Test]
    public async Task AncestorStyleBindingRefreshesChildImplicitStyle()
    {
        var firstChild = new Style(typeof(TextBlock));
        var secondChild = new Style(typeof(TextBlock));
        var first = new Style(typeof(Border));
        var second = new Style(typeof(Border));
        first.Resources[typeof(TextBlock)] = firstChild;
        second.Resources[typeof(TextBlock)] = secondChild;
        first.Seal();
        second.Seal();
        firstChild.Seal();
        secondChild.Seal();
        var parent = new Border();
        var child = new TextBlock();
        parent.Child = child;
        var source = new StyleSource(first);
        var expression = BindingOperations.SetBinding(parent, FrameworkElement.StyleProperty, new Binding(nameof(StyleSource.Value)) { Source = source });
        var before = child.Style;
        source.Value = second;
        var after = child.Style;
        var local = parent.ReadLocalValue(FrameworkElement.StyleProperty);

        await Assert.That(before).IsSameReferenceAs(firstChild);
        await Assert.That(after).IsSameReferenceAs(secondChild);
        await Assert.That(local).IsSameReferenceAs(expression);
    }

    /// <summary>Publishes a style change without mutating resource dictionaries after their first lookup.</summary>
    /// <param name="initial">The initial style.</param>
    private sealed class StyleSource(Style initial) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the style observed by the real binding.</summary>
        public Style Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = initial;
    }
}
