// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Verifies the default styles of the gallery controls switch to the system colors while the desktop uses high contrast, and back.</summary>
[NotInParallel]
public sealed class RibbonGalleryHighContrastTests
{
    /// <summary>The content of an item.</summary>
    private const string Content = "Item";

    /// <summary>The name of the highlighted state property.</summary>
    private const string IsHighlighted = "IsHighlighted";

    /// <summary>The name of the pressed state property.</summary>
    private const string IsPressed = "IsPressed";

    /// <summary>The name of the grid around an item.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that shows the state of an item.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border inside the outer one.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the border over a pressed item.</summary>
    private const string PressedStateOverlayName = "PressedStateOverlay";

    /// <summary>Verifies an item drops the brushes of the application for the system colors, and highlights itself when it is highlighted, pressed or selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemUsesTheSystemColors()
    {
        var item = Prepare(new RibbonGalleryItem { Content = Content, Background = Brushes.Red, BorderBrush = Brushes.Blue });
        var disabled = Prepare(new RibbonGalleryItem { Content = Content, IsEnabled = false });
        var outer = Find<Border>(item, OuterBorderName);
        var inner = Find<Border>(item, InnerBorderName);
        var overlay = Find<Border>(item, PressedStateOverlayName);
        var grid = Find<Grid>(item, MainGridName);
        var disabledGrid = Find<Grid>(disabled, MainGridName);

        var plain = InHighContrast(() => (
            Fill: outer.Background,
            Edge: outer.BorderBrush,
            Text: TextElement.GetForeground(grid),
            Corner: outer.CornerRadius.TopLeft,
            Gray: TextElement.GetForeground(disabledGrid),
            OverlayCorner: overlay.CornerRadius.TopLeft));
        var highlighted = InHighContrast(() =>
        {
            SetState(item, IsHighlighted, true);
            return (Fill: outer.Background, Edge: outer.BorderBrush, Text: TextElement.GetForeground(grid));
        });
        var pressed = InHighContrast(() =>
        {
            SetState(item, IsPressed, true);
            return (Fill: outer.Background, Edge: outer.BorderBrush, Overlay: overlay.Background);
        });
        SetState(item, IsPressed, false);
        SetState(item, IsHighlighted, false);
        var selected = InHighContrast(() =>
        {
            item.IsSelected = true;
            return (Fill: outer.Background, Edge: outer.BorderBrush);
        });
        var selectedAndHighlighted = InHighContrast(() =>
        {
            SetState(item, IsHighlighted, true);
            return (Edge: inner.BorderBrush, Fill: inner.Background);
        });

        await Assert.That(plain.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(plain.Edge).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(plain.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(plain.Corner).IsEqualTo(0);
        await Assert.That(plain.OverlayCorner).IsEqualTo(0);
        await Assert.That(plain.Gray).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(highlighted.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(highlighted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(pressed.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(pressed.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(pressed.Overlay).IsNotNull();
        await Assert.That(selected.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(selected.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(selectedAndHighlighted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(selectedAndHighlighted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(outer.Background).IsNotSameReferenceAs(SystemColors.HighlightBrush);
    }

    /// <summary>Verifies a category takes the system colors for its header and its text, and grays its text when it is disabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryUsesTheSystemColors()
    {
        var category = Prepare(new RibbonGalleryCategory { Header = Content });
        var disabled = Prepare(new RibbonGalleryCategory { Header = Content, IsEnabled = false });
        var grid = Find<Grid>(category, "MainGrid");
        var disabledGrid = Find<Grid>(disabled, "MainGrid");
        var border = Find<Border>(category, "HeaderBorder");
        var plainFill = border.Background;

        var contrasted = InHighContrast(() =>
            (Fill: border.Background, Edge: border.BorderBrush, Corner: border.CornerRadius.TopLeft, Text: TextElement.GetForeground(grid), Gray: TextElement.GetForeground(disabledGrid)));

        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Corner).IsEqualTo(0);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Gray).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(border.Background).IsSameReferenceAs(plainFill);
    }

    /// <summary>Verifies a gallery drops the colors of the ribbon and the background that stays behind its categories for the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryUsesTheSystemColors()
    {
        var gallery = Prepare(new RibbonGallery { Background = Brushes.Red, BorderBrush = Brushes.Blue });
        var border = Find<Border>(gallery, nameof(Border));
        var inner = Find<Border>(gallery, "InnerBorder");
        var canvas = Find<Canvas>(gallery, "BackgroundCanvas");
        var visible = canvas.Visibility;
        var innerFill = inner.Background;

        var contrasted = InHighContrast(() => (Fill: border.Background, Edge: border.BorderBrush, Inner: inner.Background, Canvas: canvas.Visibility));

        await Assert.That(visible).IsEqualTo(Visibility.Visible);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Canvas).IsEqualTo(Visibility.Collapsed);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(inner.Background).IsSameReferenceAs(innerFill);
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

    /// <summary>Sets one of the read-only state properties of an item, the way the input handling does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="property">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void SetState(RibbonGalleryItem item, string property, bool value) =>
        typeof(RibbonGalleryItem).GetProperty(property)!.GetSetMethod(true)!.Invoke(item, [value]);

    /// <summary>A source that reports high contrast.</summary>
    private sealed class HighContrastOn : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast => true;
    }
}
