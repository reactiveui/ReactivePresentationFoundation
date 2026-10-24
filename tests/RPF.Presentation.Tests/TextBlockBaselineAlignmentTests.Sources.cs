// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Preserves expression sources even when their effective alignment equals the default.</summary>
public sealed partial class TextBlockBaselineAlignmentTests
{
    /// <summary>Keeps retained layout when a repeated equal assignment leaves the effective scope unchanged.</summary>
    /// <param name="useCurrentValue">Whether to repeat a current-value assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedBaselineSourcePreservesValidLayout(bool useCurrentValue)
    {
        var child = new Run("B");
        var target = CreateMixedTarget(new Span(child) { BaselineAlignment = BaselineAlignment.Superscript });
        child.BaselineAlignment = BaselineAlignment.Baseline;
        Layout(target);
        if (useCurrentValue)
        {
            child.SetCurrentValue(Inline.BaselineAlignmentProperty, BaselineAlignment.Baseline);
        }
        else
        {
            child.BaselineAlignment = BaselineAlignment.Baseline;
        }

        await Assert.That(target.IsMeasureValid).IsTrue();
    }

    /// <summary>Treats a binding as an explicit reset, including an unresolved expression using its default.</summary>
    /// <param name="unresolved">Whether the expression cannot resolve its source path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BoundBaselineResetsEnclosingScopeUntilBindingIsCleared(bool unresolved)
    {
        const double BaselineY = 9;
        var child = new Run("B");
        var target = CreateMixedTarget(new Span(child) { BaselineAlignment = BaselineAlignment.Superscript });
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
        var binding = unresolved
            ? new Binding("Missing") { Source = new() }
            : new Binding { Source = BaselineAlignment.Baseline };
        _ = BindingOperations.SetBinding(child, Inline.BaselineAlignmentProperty, binding);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(BaselineY);
        BindingOperations.ClearBinding(child, Inline.BaselineAlignmentProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
    }
}
