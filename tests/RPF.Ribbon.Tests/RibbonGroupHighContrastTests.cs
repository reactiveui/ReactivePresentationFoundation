// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Windows.Themes;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Verifies the default style of the ribbon group, and of the buttons of a collapsed group, switch to the system colors while the desktop uses high contrast, and back.</summary>
[NotInParallel]
public sealed class RibbonGroupHighContrastTests
{
    /// <summary>The header of a group.</summary>
    private const string Clipboard = "Clipboard";

    /// <summary>The name of the grid that holds the parts of a group.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the part of a collapsed group that is the button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the border that draws the background and the border of the large button.</summary>
    private const string ButtonOuterName = "ButtonOuterBorder";

    /// <summary>The name of the border that draws the background and the border of the small button.</summary>
    private const string SmallOuterName = "OuterBorder";

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies a group that shows its controls draws square borders and its text in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GroupUsesTheSystemColors()
    {
        var group = Prepare(new RibbonGroup { Header = Clipboard, BorderBrush = Brushes.Gray });
        var grid = Find<Grid>(group, MainGridName);
        var groupBorder = Find<Border>(group, "GroupBorder");
        var separator = Find<Border>(group, "SeparatorBorder");
        var labelSeparator = Find<Border>(group, "LabelSeparatorBorder");
        var hot = Find<Border>(group, "PART_HotBackground");

        var contrasted = InHighContrast(() => (
            Text: TextElement.GetForeground(grid),
            Separator: separator.Visibility,
            Thickness: groupBorder.BorderThickness,
            Fill: groupBorder.Background,
            Edge: groupBorder.BorderBrush,
            Line: labelSeparator.Background,
            Hot: hot.Background));
        var normalText = TextElement.GetForeground(grid);

        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Separator).IsEqualTo(Visibility.Collapsed);
        await Assert.That(contrasted.Thickness).IsEqualTo(new(1));
        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Line).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Hot).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(normalText).IsNotSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(separator.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(groupBorder.BorderThickness).IsEqualTo(default(Thickness));
    }

    /// <summary>Verifies a disabled group dims its text, and uses the gray text color in high contrast.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledGroupDimsItsText()
    {
        var group = Prepare(new RibbonGroup { IsEnabled = false });
        var grid = Find<Grid>(group, MainGridName);

        var dimmed = TextElement.GetForeground(grid);
        var contrasted = InHighContrast(() => TextElement.GetForeground(grid));

        await Assert.That(dimmed).IsTypeOf<SolidColorBrush>();
        await Assert.That(((SolidColorBrush)dimmed).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(contrasted).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>Verifies a collapsed group draws its drop down and its button in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollapsedGroupUsesTheSystemColors()
    {
        RibbonGroup group = new() { Header = Clipboard };
        Collapse(group);
        _ = Prepare(group);
        var grid = Find<Grid>(group, MainGridName);
        var toggle = Find<RibbonToggleButton>(group, ToggleName);
        var popupBorder = Find<Border>(group, "PopupBorder");
        var shadow = Find<SystemDropShadowChrome>(group, "Shdw");
        var popup = Find<Popup>(group, "PART_Popup");
        _ = toggle.ApplyTemplate();
        var outer = (Border)toggle.Template!.FindName(ButtonOuterName, toggle)!;
        var label = (Border)toggle.Template.FindName("LabelBorder", toggle)!;

        var contrasted = InHighContrast(() => (
            Text: TextElement.GetForeground(grid),
            Edge: popupBorder.BorderBrush,
            Fill: popupBorder.Background,
            Corner: shadow.CornerRadius,
            Animation: popup.PopupAnimation,
            ButtonFill: outer.Background,
            ButtonEdge: outer.BorderBrush,
            ButtonCorner: outer.CornerRadius,
            Label: label.Background));

        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Corner).IsEqualTo(default(CornerRadius));
        await Assert.That(contrasted.Animation).IsEqualTo(PopupAnimation.None);
        await Assert.That(contrasted.ButtonFill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.ButtonEdge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.ButtonCorner).IsEqualTo(default(CornerRadius));
        await Assert.That(contrasted.Label).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies the button of a collapsed group in the quick access toolbar draws a square button in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QuickAccessToolBarButtonUsesTheSystemColors()
    {
        var group = new RibbonGroup { Header = Clipboard, SmallImageSource = new DrawingImage() };
        _ = typeof(RibbonControlService).GetMethod("SetIsInQuickAccessToolBar", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [group, true]);
        _ = Prepare(group);
        var toggle = Find<RibbonToggleButton>(group, ToggleName);
        _ = toggle.ApplyTemplate();
        var outer = (Border)toggle.Template!.FindName(SmallOuterName, toggle)!;
        var normalCorner = outer.CornerRadius;

        var contrasted = InHighContrast(() => (outer.CornerRadius, outer.BorderBrush, outer.Background));
        toggle.IsChecked = true;
        var checkedContrasted = InHighContrast(() => (outer.Background, outer.BorderBrush));

        await Assert.That(normalCorner).IsNotEqualTo(default(CornerRadius));
        await Assert.That(contrasted.CornerRadius).IsEqualTo(default(CornerRadius));
        await Assert.That(contrasted.BorderBrush).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(contrasted.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(checkedContrasted.Background).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(checkedContrasted.BorderBrush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
    }

    /// <summary>Collapses a group the way the size of the group does.</summary>
    /// <param name="group">The group.</param>
    private static void Collapse(RibbonGroup group) => _ = typeof(RibbonGroup).GetProperty(nameof(RibbonGroup.IsCollapsed))!.GetSetMethod(true)!.Invoke(group, [true]);

    /// <summary>Activates the default style of a group and applies its template.</summary>
    /// <typeparam name="T">The type of the group.</typeparam>
    /// <param name="control">The group.</param>
    /// <returns>The same group, with its template applied.</returns>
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

    /// <summary>Reads values while the desktop uses high contrast.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="read">The function that reads the values.</param>
    /// <returns>The values.</returns>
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

    /// <summary>A source that reports high contrast.</summary>
    private sealed class HighContrastOn : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast => true;
    }
}
