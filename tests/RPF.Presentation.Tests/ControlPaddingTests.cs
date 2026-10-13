// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies control padding contributes to default content layout.</summary>
public sealed class ControlPaddingTests
{
    /// <summary>The content width.</summary>
    private const double ContentWidth = 40;

    /// <summary>The content height.</summary>
    private const double ContentHeight = 30;

    /// <summary>The uniform content inset.</summary>
    private const double Inset = 6;

    /// <summary>The combined opposite insets.</summary>
    private const double BothInsets = Inset + Inset;

    /// <summary>The available layout extent.</summary>
    private const double Extent = 100;

    /// <summary>Padding adds to desired size and offsets the child.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PaddingMeasuresAndArrangesDefaultContent()
    {
        var child = new Border
        {
            Width = ContentWidth,
            Height = ContentHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var control = new ContentControl { Content = child, Padding = new(Inset) };
        control.Measure(new(Extent, Extent));
        var desired = control.DesiredSize;
        control.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(desired).IsEqualTo(new(ContentWidth + BothInsets, ContentHeight + BothInsets));
        await Assert.That(child.Bounds.X).IsEqualTo(Inset);
        await Assert.That(child.Bounds.Y).IsEqualTo(Inset);
    }

    /// <summary>Nonfinite and negative padding are rejected before storage changes.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PaddingRejectsInvalidThickness()
    {
        var control = new Control { Padding = new(Inset) };
        foreach (var invalid in new[] { new Thickness(double.NaN), new Thickness(double.PositiveInfinity), new Thickness(-1) })
        {
            await Assert.That(() => control.Padding = invalid).Throws<ArgumentException>();
        }

        await Assert.That(control.Padding).IsEqualTo(new(Inset));
    }
}
