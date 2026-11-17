// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="StatusBar"/>, <see cref="StatusBarItem"/> and the separators of a status bar from the Aero2 theme
/// dictionary: the template trees, the values and the drawing.
/// </summary>
public sealed class Aero2StatusBarThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The padding of a status bar item.</summary>
    private const double ItemPadding = 3;

    /// <summary>The margin of a separator of a status bar.</summary>
    private const double SeparatorMargin = 2;

    /// <summary>The minimum width and height of a separator of a status bar.</summary>
    private const double MinimumLine = 1;

    /// <summary>The index of the separator among the items of the probe.</summary>
    private const int SeparatorIndex = 1;

    /// <summary>The background of a status bar.</summary>
    private const string BarBackground = "#FFF1EDED";

    /// <summary>A status bar has a border around the presenter of its items, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BarTemplateIsABorderAroundTheItems()
    {
        var bar = CreateBar();
        var border = (Border)VisualTreeHelper.GetChild(bar, 0);
        await Assert.That(DependencyPropertyHelper.GetValueSource(bar, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Child).IsTypeOf<ItemsPresenter>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.Background)).IsEqualTo(BarBackground);
        await Assert.That(bar.IsTabStop).IsFalse();
    }

    /// <summary>The style gives the status bar the control text color and the status font of the system.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BarStyleSetsTheThemeValues()
    {
        var bar = CreateBar();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(bar.Background)).IsEqualTo(BarBackground);
        await Assert.That(bar.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(bar.FontFamily).IsEqualTo(SystemFonts.StatusFontFamily);
        await Assert.That(bar.FontSize).IsEqualTo(SystemFonts.StatusFontSize);
        await Assert.That(bar.FontStyle).IsEqualTo(SystemFonts.StatusFontStyle);
        await Assert.That(bar.FontWeight).IsEqualTo(SystemFonts.StatusFontWeight);
    }

    /// <summary>A status bar item has a border with padding around a content presenter that follows the content alignments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateIsABorderAroundThePresenter()
    {
        var item = (StatusBarItem)CreateBar().ItemContainerGenerator.ContainerFromIndex(0)!;
        var border = (Border)VisualTreeHelper.GetChild(item, 0);
        var presenter = (ContentPresenter)border.Child;
        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(ItemPadding));
        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((HorizontalAlignment.Left, VerticalAlignment.Center));
        await Assert.That(presenter.Content).IsSameReferenceAs(item.Content);
        await Assert.That(item.IsTabStop).IsFalse();
        await Assert.That(AutomationProperties.GetIsOffscreenBehavior(item)).IsEqualTo(IsOffscreenBehavior.FromClip);
    }

    /// <summary>A disabled status bar item has the gray text color of the system; enabling it restores the text color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledItemHasTheGrayTextBrush()
    {
        var bar = CreateBar();
        var item = (StatusBarItem)bar.ItemContainerGenerator.ContainerFromIndex(0)!;
        var enabled = item.Foreground;
        item.IsEnabled = false;
        var disabled = item.Foreground;
        item.IsEnabled = true;
        await Assert.That(enabled).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(item.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
    }

    /// <summary>A separator among the items is its own container, takes the separator style of the status bar and its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SeparatorTakesTheStatusBarSeparatorStyle()
    {
        var bar = CreateBar();
        var separator = (Separator)bar.ItemContainerGenerator.ContainerFromIndex(SeparatorIndex)!;
        var border = (Border)VisualTreeHelper.GetChild(separator, 0);
        await Assert.That(separator).IsSameReferenceAs(bar.Items[SeparatorIndex]);
        await Assert.That(separator.Background).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That((separator.MinWidth, separator.MinHeight)).IsEqualTo((MinimumLine, MinimumLine));
        await Assert.That(separator.Margin).IsEqualTo(new(SeparatorMargin));
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
    }

    /// <summary>The status bar and its items draw only what their templates draw: the bar background in the normal state and the new one after a change.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StatusBarRendersTheBorderOfItsTemplate()
    {
        var bar = CreateBar();
        var border = (Border)VisualTreeHelper.GetChild(bar, 0);
        using var own = new DrawingRecorder();
        bar.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        bar.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(BarBackground);
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
    }

    /// <summary>Creates a status bar with an item, a separator and an item, laid out in a panel.</summary>
    /// <returns>The status bar.</returns>
    private static StatusBar CreateBar()
    {
        var bar = new StatusBar();
        _ = bar.Items.Add(new StatusBarItem { Content = CreateContent() });
        _ = bar.Items.Add(new Separator());
        _ = bar.Items.Add(new StatusBarItem { Content = CreateContent() });
        var host = new StackPanel();
        _ = host.Children.Add(bar);
        _ = bar.ApplyTemplate();
        bar.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        bar.Arrange(new(0, 0, bar.DesiredSize.Width, bar.DesiredSize.Height));
        bar.UpdateLayout();
        return bar;
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
#endif
