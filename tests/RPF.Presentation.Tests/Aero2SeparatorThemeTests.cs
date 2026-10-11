// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="Separator"/> from the Aero2 theme dictionary: the template tree, the values and the drawing.</summary>
public sealed class Aero2SeparatorThemeTests
{
    /// <summary>The height of the line of a separator.</summary>
    private const double LineHeight = 1;

    /// <summary>The top and bottom margin of a separator.</summary>
    private const double VerticalMargin = 2;

    /// <summary>The height of the separator with its margins: the line and the margin above and below it.</summary>
    private const double SeparatorHeight = 5;

    /// <summary>The margin of a separator.</summary>
    private static readonly Thickness Margins = new(0, VerticalMargin, 0, VerticalMargin);

    /// <summary>A separator has a single border of one pixel height, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateIsABorderOfOnePixelHeight()
    {
        var separator = Aero2ButtonThemeTests.Host(new Separator());
        await Assert.That(DependencyPropertyHelper.GetValueSource(separator, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(separator)).IsEqualTo(1);
        var border = (Border)VisualTreeHelper.GetChild(separator, 0);
        await Assert.That(border.Height).IsEqualTo(LineHeight);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Child).IsNull();
        await Assert.That(border.Background).IsSameReferenceAs(separator.Background);
    }

    /// <summary>The style gives the separator the dark control color, the margin and no focus; it is disabled by default.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var separator = Aero2ButtonThemeTests.Host(new Separator());
        await Assert.That(separator.Background).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(separator.Margin).IsEqualTo(Margins);
        await Assert.That(separator.Focusable).IsFalse();
        await Assert.That(separator.IsEnabled).IsFalse();
    }

    /// <summary>The separator measures the height of its line and its margins.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SeparatorMeasuresTheLineAndTheMargins()
    {
        var separator = Aero2ButtonThemeTests.Host(new Separator());
        await Assert.That(separator.DesiredSize).IsEqualTo(new(0, SeparatorHeight));
    }

    /// <summary>A separator draws only what its template draws: the line in the dark control color, and a local background after it is set.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SeparatorRendersTheBorderOfItsTemplate()
    {
        var separator = Aero2ButtonThemeTests.Host(new Separator());
        var border = (Border)VisualTreeHelper.GetChild(separator, 0);
        using var own = new DrawingRecorder();
        separator.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        separator.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.ControlDarkBrush));
        await Assert.That(normal.Rect.Height).IsEqualTo(LineHeight);
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
    }
}
#endif
