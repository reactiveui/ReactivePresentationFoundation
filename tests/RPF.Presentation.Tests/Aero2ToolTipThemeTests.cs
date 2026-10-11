// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="ToolTip"/> from the Aero2 theme dictionary: the template tree, the values and the drawing.</summary>
public sealed class Aero2ToolTipThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The name of the border part.</summary>
    private const string BorderName = "Border";

    /// <summary>The background of a tool tip.</summary>
    private const string Background = "#FFF1F2F7";

    /// <summary>The border of a tool tip.</summary>
    private const string BorderColor = "#FF767676";

    /// <summary>The text color of a tool tip.</summary>
    private const string ForegroundColor = "#FF575757";

    /// <summary>The horizontal padding of a tool tip.</summary>
    private const double PaddingX = 6;

    /// <summary>The vertical padding of a tool tip.</summary>
    private const double PaddingY = 4;

    /// <summary>A tool tip has a border holding a content presenter that takes its content, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheBorderAndThePresenter()
    {
        var content = CreateContent();
        var toolTip = Aero2ButtonThemeTests.Host(new ToolTip { Content = content });
        await Assert.That(DependencyPropertyHelper.GetValueSource(toolTip, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(toolTip)).IsEqualTo(1);
        var border = (Border)VisualTreeHelper.GetChild(toolTip, 0);
        await Assert.That(border.Name).IsEqualTo(BorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(border)).IsEqualTo(1);
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(border, 0);
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(presenter.Margin).IsEqualTo(new(PaddingX, PaddingY, PaddingX, PaddingY));
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(presenter.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(presenter.SnapsToDevicePixels).IsTrue();
        await Assert.That(toolTip.Template!.FindName(BorderName, toolTip)).IsSameReferenceAs(border);
    }

    /// <summary>The style gives the tool tip the colors, border, padding, status font and hints of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var toolTip = Aero2ButtonThemeTests.Host(new ToolTip { Content = CreateContent() });
        var border = Aero2ButtonThemeTests.Part<Border>(toolTip, BorderName);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toolTip.Background)).IsEqualTo(Background);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toolTip.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toolTip.Foreground)).IsEqualTo(ForegroundColor);
        await Assert.That(toolTip.BorderThickness).IsEqualTo(new(1));
        await Assert.That(toolTip.Padding).IsEqualTo(new(PaddingX, PaddingY, PaddingX, PaddingY));
        await Assert.That(toolTip.FontFamily).IsEqualTo(SystemFonts.StatusFontFamily);
        await Assert.That(toolTip.FontSize).IsEqualTo(SystemFonts.StatusFontSize);
        await Assert.That(toolTip.FontStyle).IsEqualTo(SystemFonts.StatusFontStyle);
        await Assert.That(toolTip.FontWeight).IsEqualTo(SystemFonts.StatusFontWeight);
        await Assert.That(toolTip.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(toolTip.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(toolTip.HasDropShadow).IsFalse();
        await Assert.That(RenderOptions.GetClearTypeHint(toolTip)).IsEqualTo(ClearTypeHint.Enabled);
        await Assert.That(toolTip.SnapsToDevicePixels).IsTrue();
        await Assert.That(toolTip.Focusable).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.Background)).IsEqualTo(Background);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
    }

    /// <summary>A tool tip with a local background keeps it, and the border follows.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalValuesComeBeforeTheThemeStyle()
    {
        var toolTip = Aero2ButtonThemeTests.Host(new ToolTip { Content = CreateContent(), Background = Brushes.Red });
        var border = Aero2ButtonThemeTests.Part<Border>(toolTip, BorderName);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toolTip.BorderBrush)).IsEqualTo(BorderColor);
    }

    /// <summary>A tool tip draws only what its template draws: the border with its background, and the new background when it changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToolTipRendersTheBorderOfItsTemplate()
    {
        var toolTip = Aero2ButtonThemeTests.Host(new ToolTip { Content = CreateContent() });
        var border = Aero2ButtonThemeTests.Part<Border>(toolTip, BorderName);
        using var own = new DrawingRecorder();
        toolTip.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        toolTip.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(Background);
        await Assert.That(normal.Pen).IsEqualTo(BorderColor);
        await Assert.That(normal.Thickness).IsEqualTo(1.0);
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
#endif
