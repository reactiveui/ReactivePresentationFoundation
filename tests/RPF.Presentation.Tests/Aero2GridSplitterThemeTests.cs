// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="GridSplitter"/> from the Aero2 theme dictionary: the template, the values, the preview style and the drawing.</summary>
public sealed class Aero2GridSplitterThemeTests
{
    /// <summary>The size of the hosted splitter.</summary>
    private const double SplitterSize = 20;

    /// <summary>The color of the preview rectangle.</summary>
    private const string PreviewColor = "#80000000";

    /// <summary>The width of the border the test gives the splitter.</summary>
    private const double BorderWidth = 2;

    /// <summary>The border thickness the test gives the splitter.</summary>
    private static readonly Thickness Border2 = new(BorderWidth);

    /// <summary>A splitter has a single border of its template that takes the border and background of the control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateIsABorderThatTakesTheSplitterBrushes()
    {
        var splitter = Aero2ButtonThemeTests.Host(new GridSplitter { BorderThickness = Border2, BorderBrush = Brushes.Red });
        await Assert.That(DependencyPropertyHelper.GetValueSource(splitter, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(splitter)).IsEqualTo(1);
        var border = (Border)VisualTreeHelper.GetChild(splitter, 0);
        await Assert.That(border.Child).IsNull();
        await Assert.That(border.Background).IsSameReferenceAs(splitter.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.BorderThickness).IsEqualTo(Border2);
    }

    /// <summary>The style gives the splitter the control color and the preview style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheBackgroundAndThePreviewStyle()
    {
        var splitter = Aero2ButtonThemeTests.Host(new GridSplitter());
        await Assert.That(splitter.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(splitter.PreviewStyle).IsNotNull();
        await Assert.That(DependencyPropertyHelper.GetValueSource(splitter, GridSplitter.PreviewStyleProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
    }

    /// <summary>The preview style has a translucent rectangle as its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreviewStyleIsATranslucentRectangle()
    {
        var splitter = Aero2ButtonThemeTests.Host(new GridSplitter());
        var rectangle = Aero2ButtonThemeTests.FocusRectangle(splitter.PreviewStyle!);
        await Assert.That(rectangle).IsTypeOf<Rectangle>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(rectangle.Fill)).IsEqualTo(Aero2ButtonThemeTests.ColorOf(ThemeBrush(PreviewColor)));
    }

    /// <summary>A splitter draws only the background of its template, in the control color, and draws nothing itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SplitterRendersTheBorderOfItsTemplate()
    {
        var splitter = Aero2ButtonThemeTests.Host(new GridSplitter { Width = SplitterSize, Height = SplitterSize });
        var border = (Border)VisualTreeHelper.GetChild(splitter, 0);
        using var own = new DrawingRecorder();
        splitter.RenderDrawing(own);
        var recorded = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(recorded.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.ControlBrush));
    }

    /// <summary>Creates a solid brush from a color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The brush.</returns>
    private static SolidColorBrush ThemeBrush(string color) => new((Color)ColorConverter.ConvertFromString(color)!);
}
#endif
