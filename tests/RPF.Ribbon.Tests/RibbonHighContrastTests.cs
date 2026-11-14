// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Verifies the default styles of the ribbon controls switch to the system colors while the desktop uses high contrast, and back.</summary>
[NotInParallel]
public sealed class RibbonHighContrastTests
{
    /// <summary>A label.</summary>
    private const string Label = "Recent";

    /// <summary>The radius of the corners of the border of a control group outside high contrast.</summary>
    private const double GroupCorner = 2;

    /// <summary>Verifies the separator draws its line, or its label and border, in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorUsesTheSystemColors()
    {
        var line = Prepare(new RibbonSeparator { BorderBrush = Brushes.Gray });
        var labeled = Prepare(new RibbonSeparator { Label = Label, Background = Brushes.Red });
        var stroke = Find<Line>(line, nameof(Line));
        var highlight = Find<Line>(line, "HighlightLine");
        var border = Find<Border>(labeled, "MainBorder");
        var text = Find<TextBlock>(labeled, "Text");

        var contrasted = InHighContrast(() =>
            (Line: stroke.Stroke, Highlight: highlight.Stroke, Fill: border.Background, Edge: border.BorderBrush, Text: text.Foreground));

        await Assert.That(contrasted.Line).IsSameReferenceAs(SystemColors.InfoTextBrush);
        await Assert.That(contrasted.Highlight).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(stroke.Stroke).IsSameReferenceAs(Brushes.Gray);
        await Assert.That(highlight.Stroke).IsSameReferenceAs(Brushes.White);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies the control group draws a square border in the light system color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlGroupUsesTheSystemColors()
    {
        var group = Prepare(new RibbonControlGroup { BorderBrush = Brushes.Gray });
        var border = Find<Border>(group, "MainBorder");

        var contrasted = InHighContrast(() => (border.BorderBrush, border.CornerRadius.TopLeft));

        await Assert.That(contrasted.BorderBrush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Gray);
        await Assert.That(border.CornerRadius.TopLeft).IsEqualTo(GroupCorner);
    }

    /// <summary>Verifies the tooltip takes the tooltip colors of the system and drops its highlight and its shadow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipUsesTheSystemColors()
    {
        var toolTip = Prepare(new RibbonToolTip { Title = Label, Background = Brushes.Red, HasDropShadow = true });
        var border = Find<Border>(toolTip, nameof(Border));
        var inner = Find<Border>(toolTip, "InnerBorder");
        var shadow = Find<SystemDropShadowChrome>(toolTip, "Shadow");
        var shadowColor = shadow.Color;

        var contrasted = InHighContrast(() => (Fill: border.Background, Edge: border.BorderBrush, Inner: inner.Background, Shadow: shadow.Color));

        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.InfoBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.InfoTextBrush);
        await Assert.That(contrasted.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Shadow).IsEqualTo(Colors.Transparent);
        await Assert.That(shadowColor).IsNotEqualTo(Colors.Transparent);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(shadow.Color).IsEqualTo(shadowColor);
    }

    /// <summary>Verifies the context menu takes the menu colors of the system and drops the background it keeps behind its items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContextMenuUsesTheSystemColors()
    {
        var menu = Prepare(new RibbonContextMenu());
        var border = Find<Border>(menu, "PART_ResizeBorder");
        var inner = Find<Border>(menu, "SubMenuInnerBorder");
        var canvas = Find<Canvas>(menu, "BackgroundCanvas");
        var visible = canvas.Visibility;

        var contrasted = InHighContrast(() => (Fill: border.Background, Edge: border.BorderBrush, Inner: inner.Background, Canvas: canvas.Visibility));

        await Assert.That(visible).IsEqualTo(Visibility.Visible);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Canvas).IsEqualTo(Visibility.Collapsed);
        await Assert.That(canvas.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies the button drops the brushes of the application for the menu colors of the system, and grays its text when it is disabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonButton { Label = Label, Background = Brushes.Red, BorderBrush = Brushes.Blue });
        var disabled = Prepare(new RibbonButton { Label = Label, IsEnabled = false });
        var outer = Find<Border>(button, "OuterBorder");
        var disabledOuter = Find<Border>(disabled, "OuterBorder");

        var contrasted = InHighContrast(() =>
            (Fill: outer.Background, Edge: outer.BorderBrush, Text: TextElement.GetForeground(outer), Corner: outer.CornerRadius.TopLeft, Gray: TextElement.GetForeground(disabledOuter)));

        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Corner).IsEqualTo(0);
        await Assert.That(contrasted.Gray).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(outer.BorderBrush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Reads values while a source reports high contrast, and returns to the setting of the desktop afterwards.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="read">Reads the values.</param>
    /// <returns>The values read under high contrast.</returns>
    private static T InHighContrast<T>(Func<T> read)
    {
        try
        {
            PresentationRuntime.HighContrastSource = new HighContrastOn();
            return read();
        }
        finally
        {
            PresentationRuntime.HighContrastSource = null;
        }
    }

    /// <summary>Activates the default style of a control and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to prepare.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a named element of the template of a control.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    private static T Find<T>(Control control, string name)
        where T : FrameworkElement => (T)control.Template!.FindName(name, control)!;

    /// <summary>A source that reports high contrast.</summary>
    private sealed class HighContrastOn : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast => true;
    }
}
