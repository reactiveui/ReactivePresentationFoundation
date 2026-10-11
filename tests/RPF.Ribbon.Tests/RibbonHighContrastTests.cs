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

    /// <summary>The name of the canvas behind the content of a menu.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the border around the popup of a menu.</summary>
    private const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the grid that holds a menu item or button.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the check mark of a check box or a menu item.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the border around the popup of an application menu or item.</summary>
    private const string PopupBorderName = "PopupBorder";

    /// <summary>The name of the border around a control.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the border that draws the background and the border of a button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The width of the caption buttons of a ribbon window under high contrast.</summary>
    private const double HighContrastButtonWidth = 18;

    /// <summary>The left margin of the quick access toolbar under high contrast.</summary>
    private const double QuickAccessToolBarLeftMargin = 4;

    /// <summary>The right margin of the quick access toolbar under high contrast.</summary>
    private const double QuickAccessToolBarRightMargin = 6;

    /// <summary>The name of the border inside the border of a contextual tab group.</summary>
    private const string ContextualGroupInnerBorderName = "InnerBorder";

    /// <summary>The height of the border around the groups of a ribbon.</summary>
    private const double GroupsHeight = 91;

    /// <summary>The height of the border around the groups of a ribbon under high contrast.</summary>
    private const double HighContrastGroupsHeight = 94;

    /// <summary>The width of the lines beside the quick access toolbar in the title bar outside high contrast.</summary>
    private const double QuickAccessToolBarBorderWidth = 3;

    /// <summary>The radius of the upper corners of a tab header outside high contrast.</summary>
    private const double TabHeaderCorner = 3;

    /// <summary>The radius of the corners of the border of a control group outside high contrast.</summary>
    private const double GroupCorner = 2;

    /// <summary>The radius of the corners of a split button and a split menu item outside high contrast.</summary>
    private const double SplitCorner = 2;

    /// <summary>The width and the height a combo box is measured with.</summary>
    private const double HighContrastArea = 300;

    /// <summary>The margin of the line left of the quick access toolbar under high contrast.</summary>
    private static readonly Thickness HighContrastLeftMargin = new(10, 1, 2, 2);

    /// <summary>The margin of the line right of the quick access toolbar under high contrast.</summary>
    private static readonly Thickness HighContrastRightMargin = new(0, 1, 2, 2);

    /// <summary>Verifies the separator draws its line, or its label and border, in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorUsesTheSystemColors()
    {
        var line = Prepare(new RibbonSeparator { BorderBrush = Brushes.Gray });
        var labeled = Prepare(new RibbonSeparator { Label = Label, Background = Brushes.Red });
        var stroke = Find<Line>(line, nameof(Line));
        var highlight = Find<Line>(line, "HighlightLine");
        var border = Find<Border>(labeled, MainBorderName);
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
        var border = Find<Border>(group, MainBorderName);

        var contrasted = InHighContrast(() => (border.BorderBrush, border.CornerRadius.TopLeft));

        await Assert.That(contrasted.BorderBrush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Gray);
        await Assert.That(border.CornerRadius.TopLeft).IsEqualTo(GroupCorner);
    }

    /// <summary>Verifies the quick access toolbar takes the margin of high contrast, and its overflow popup the system colors and square corners.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QuickAccessToolBarUsesTheSystemColors()
    {
        var qat = Prepare(new RibbonQuickAccessToolBar { Background = Brushes.Red, BorderBrush = Brushes.Gray });
        var border = Find<Border>(qat, PopupBorderName);
        var shadow = Find<SystemDropShadowChrome>(qat, "Shdw");
        var margin = qat.Margin;

        var contrasted = InHighContrast(() => (qat.Margin, border.Background, border.BorderBrush, border.CornerRadius.TopLeft, shadow.CornerRadius.TopLeft));

        await Assert.That(contrasted.Margin).IsEqualTo(new(QuickAccessToolBarLeftMargin, 0, QuickAccessToolBarRightMargin, 0));
        await Assert.That(contrasted.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.BorderBrush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Item4).IsEqualTo(0);
        await Assert.That(contrasted.Item5).IsEqualTo(0);
        await Assert.That(qat.Margin).IsEqualTo(margin);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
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
        var canvas = Find<Canvas>(menu, BackgroundCanvasName);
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
        var outer = Find<Border>(button, OuterBorderName);
        var disabledOuter = Find<Border>(disabled, OuterBorderName);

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

    /// <summary>Verifies the toggle button drops the brushes of the application for the system colors, and highlights itself while it is checked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonToggleButton { Label = Label, Background = Brushes.Red, BorderBrush = Brushes.Blue });
        var selected = Prepare(new RibbonToggleButton { Label = Label, IsChecked = true, CheckedBackground = Brushes.Green });
        var outer = Find<Border>(button, OuterBorderName);
        var grid = Find<Grid>(button, MainGridName);
        var checkedOuter = Find<Border>(selected, OuterBorderName);

        var contrasted = InHighContrast(() =>
            (Fill: outer.Background, Edge: outer.BorderBrush, Text: TextElement.GetForeground(grid), Corner: outer.CornerRadius.TopLeft, Marked: checkedOuter.Background));

        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Corner).IsEqualTo(0);
        await Assert.That(contrasted.Marked).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(checkedOuter.Background).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies the check box draws its box with the gradients and the check mark of high contrast, and shows the check mark when it is checked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckBoxUsesTheSystemColors()
    {
        var box = Prepare(new RibbonCheckBox { Label = Label, IsChecked = true, CheckedBorderBrush = Brushes.Green });
        var part = Find<Border>(box, "PART_CheckBorder");
        var middle = Find<Border>(box, "MiddleBorder");
        var mark = Find<System.Windows.Shapes.Path>(box, CheckMarkName);
        var main = Find<Border>(box, MainBorderName);
        var normal = (Edge: part.BorderBrush, mark.Data);

        var contrasted = InHighContrast(() =>
            (Edge: part.BorderBrush as LinearGradientBrush, Fill: middle.Background, Mark: mark.Fill, mark.Data, Text: TextElement.GetForeground(main)));
        var shown = InHighContrast(static () => Find<System.Windows.Shapes.Path>(Prepare(new RibbonCheckBox { IsChecked = true }), CheckMarkName).Opacity);

        await Assert.That(contrasted.Edge).IsNotNull();
        await Assert.That(contrasted.Edge!.GradientStops[0].Color).IsEqualTo(SystemColors.ControlDarkColor);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Mark).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(contrasted.Data).IsNotSameReferenceAs(normal.Data);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(normal.Edge).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies the text box draws its box in the system colors, and gives itself the window background so that the caret is visible.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextBoxUsesTheSystemColors()
    {
        var box = Prepare(new RibbonTextBox { Label = Label, BorderBrush = Brushes.Blue });
        var part = Find<Border>(box, nameof(Border));
        var main = Find<Border>(box, MainBorderName);
        var normal = (Fill: part.Background, Edge: part.BorderBrush, Window: box.Background);

        var contrasted = InHighContrast(() => (Fill: part.Background, Edge: part.BorderBrush, Text: TextElement.GetForeground(main), Window: box.Background));
        var disabled = InHighContrast(() =>
        {
            box.IsEnabled = false;
            return TextElement.GetForeground(main);
        });

        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Window).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(normal.Fill).IsSameReferenceAs(normal.Window);
        await Assert.That(normal.Edge).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>
    /// Verifies the combo box, editable or not, draws its box, its popup and its text in the system colors, and its toggle button highlighted while the
    /// text box has the focus, and goes back to the brushes of the application.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ComboBoxUsesTheSystemColors()
    {
        var comboBox = Prepare(new RibbonComboBox { Label = Label, BorderBrush = Brushes.Blue });
        var editable = Prepare(new RibbonComboBox { Label = Label, IsEditable = true, BorderBrush = Brushes.Blue });
        var box = Find<Border>(comboBox, nameof(Border));
        var main = Find<Border>(comboBox, MainBorderName);
        var menuBorder = Find<Border>(comboBox, MenuBorderName);
        var shadow = Find<SystemDropShadowChrome>(comboBox, "Shadow");
        var editableBox = Find<Border>(editable, nameof(Border));
        var normal = (Fill: box.Background, Edge: box.BorderBrush, Window: comboBox.Background, Menu: menuBorder.Background);

        var contrasted = InHighContrast(() => (
            Fill: box.Background,
            Edge: box.BorderBrush,
            Text: TextElement.GetForeground(main),
            Window: comboBox.Background,
            Menu: menuBorder.Background,
            MenuEdge: menuBorder.BorderBrush,
            Shadow: shadow.Color,
            EditableEdge: editableBox.BorderBrush,
            EditableWindow: editable.Background));
        editable.Measure(new(HighContrastArea, HighContrastArea));
        var toggle = Find<RibbonToggleButton>(editable, "PART_ToggleButton");
        var outerBorder = (Border)toggle.Template!.FindName(OuterBorderName, toggle)!;
        var arrow = (Shape)toggle.Template.FindName("Arrow", toggle)!;
        var checkedToggle = InHighContrast(() =>
        {
            toggle.IsChecked = true;
            return (outerBorder.Background, arrow.Fill);
        });
        var disabled = InHighContrast(() =>
        {
            comboBox.IsEnabled = false;
            return TextElement.GetForeground(main);
        });

        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Window).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(contrasted.Menu).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.MenuEdge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Shadow).IsEqualTo(Colors.Transparent);
        await Assert.That(contrasted.EditableEdge).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(contrasted.EditableWindow).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(checkedToggle.Background).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(checkedToggle.Fill).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(normal.Fill).IsSameReferenceAs(normal.Window);
        await Assert.That(normal.Edge).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(normal.Menu).IsNotSameReferenceAs(SystemColors.MenuBrush);
    }

    /// <summary>Verifies the radio button drops the brushes of the application for the system colors, and highlights itself while it is checked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RadioButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonRadioButton { Label = Label, Background = Brushes.Red, BorderBrush = Brushes.Blue });
        var selected = Prepare(new RibbonRadioButton { Label = Label, IsChecked = true, CheckedBackground = Brushes.Green });
        var outer = Find<Border>(button, OuterBorderName);
        var checkedOuter = Find<Border>(selected, OuterBorderName);

        var contrasted = InHighContrast(() =>
            (Fill: outer.Background, Edge: outer.BorderBrush, Text: TextElement.GetForeground(outer), Corner: outer.CornerRadius.TopLeft, Marked: checkedOuter.Background));

        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Corner).IsEqualTo(0);
        await Assert.That(contrasted.Marked).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(checkedOuter.Background).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies the caption buttons of the ribbon window shrink to a fixed width under high contrast, and return to the width of the system afterwards.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RibbonWindowButtonsHaveAFixedWidth()
    {
        var window = Prepare(new RibbonWindow());
        var close = Find<Button>(window, "PART_CloseWindowButton");

        var contrasted = InHighContrast(() => close.Width);

        await Assert.That(contrasted).IsEqualTo(HighContrastButtonWidth);
        await Assert.That(double.IsNaN(close.Width)).IsTrue();
    }

    /// <summary>Verifies the menu item draws its borders, its check mark and its text in the system colors, and its states in the highlight colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MenuItemUsesTheSystemColors()
    {
        var item = Prepare(new RibbonMenuItem { Header = Label, IsChecked = true });
        var border = Find<Border>(item, nameof(Border));
        var menuBorder = Find<Border>(item, MenuBorderName);
        var inner = Find<Border>(item, "SubMenuInnerBorder");
        var checkMark = Find<System.Windows.Shapes.Path>(item, CheckMarkName);
        var checkBorder = Find<Border>(item, "CheckMarkBorder");
        var main = Find<Grid>(item, MainGridName);
        var canvas = Find<Canvas>(item, BackgroundCanvasName);
        var normal = (border.CornerRadius.TopLeft, checkMark.Data, canvas.Visibility);

        var contrasted = InHighContrast(() =>
            (border.CornerRadius.TopLeft, Edge: menuBorder.BorderBrush, Fill: menuBorder.Background, Inner: inner.Background, Mark: checkMark.Fill, checkMark.Data,
                Box: checkBorder.Background, Text: TextElement.GetForeground(main), canvas.Visibility));
        var highlighted = InHighContrast(() =>
        {
            item.MouseOverBackground = Brushes.Red;
            SetHighlighted(item, true);
            return (Fill: border.Background, Edge: border.BorderBrush, Text: TextElement.GetForeground(main));
        });

        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Inner).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Mark).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Data).IsNotSameReferenceAs(normal.Data);
        await Assert.That(contrasted.Box).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(normal.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(highlighted.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(highlighted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
    }

    /// <summary>Verifies the menu button draws the border of its popup and its text in the system colors, and a disabled button in the gray text color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MenuButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonMenuButton { Label = Label });
        var menuBorder = Find<Border>(button, MenuBorderName);
        var resize = Find<Border>(button, "ResizeControl");
        var main = Find<Grid>(button, MainGridName);
        var normal = (menuBorder.CornerRadius.TopLeft, resize.Background);

        var contrasted = InHighContrast(() =>
            (Edge: menuBorder.BorderBrush, Fill: menuBorder.Background, menuBorder.CornerRadius.TopLeft, Bar: resize.Background, Text: TextElement.GetForeground(main)));
        var disabled = InHighContrast(() =>
        {
            button.IsEnabled = false;
            return TextElement.GetForeground(main);
        });

        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Bar).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(normal.TopLeft).IsEqualTo(GroupCorner);
        await Assert.That(normal.Background).IsNotSameReferenceAs(SystemColors.MenuBrush);
    }

    /// <summary>Verifies the tab draws the lines beside its header in the dark system color, and hides the canvas that repeats the background of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TabUsesTheSystemColors()
    {
        var tab = Prepare(new RibbonTab { IsSelected = true });
        var line = Find<Line>(tab, "OuterLeftLine");
        var canvas = Find<Canvas>(tab, BackgroundCanvasName);
        var normalCanvas = canvas.Visibility;

        var contrasted = InHighContrast(() => (line.Stroke, Canvas: canvas.Visibility));

        await Assert.That(contrasted.Stroke).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Canvas).IsEqualTo(Visibility.Collapsed);
        await Assert.That(normalCanvas).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies the tab header loses its rounded corners and its colors under high contrast, and takes the colors of a menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TabHeaderUsesTheSystemColors()
    {
        var header = Prepare(new RibbonTabHeader { Background = Brushes.Red });
        var outer = Find<Border>(header, "PART_OuterBorder");
        var grid = Find<Grid>(header, "MainGrid");
        var normal = (outer.CornerRadius, outer.Background);

        var contrasted = InHighContrast(() => (Corners: outer.CornerRadius, Fill: outer.Background, Text: TextElement.GetForeground(grid)));

        await Assert.That(normal).IsEqualTo((new CornerRadius(TabHeaderCorner, TabHeaderCorner, 0, 0), (Brush)Brushes.Red));
        await Assert.That(contrasted.Corners).IsEqualTo(default(CornerRadius));
        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
    }

    /// <summary>Verifies the split button draws its parts without corners, its popup border and its text in the system colors, and its checked state in the highlight color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SplitButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label });
        var outer = Find<Border>(button, OuterBorderName);
        var menuBorder = Find<Border>(button, MenuBorderName);
        var header = Find<RibbonButton>(button, "PART_HeaderButton");
        var main = Find<Grid>(button, MainGridName);
        var normal = (outer.CornerRadius.TopLeft, header.CornerRadius.TopLeft);

        var contrasted = InHighContrast(() =>
            (outer.CornerRadius.TopLeft, header.CornerRadius.TopLeft, Edge: menuBorder.BorderBrush, Fill: menuBorder.Background, Text: TextElement.GetForeground(main)));
        var checkedContrast = InHighContrast(() =>
        {
            button.IsChecked = true;
            return outer.Background;
        });

        await Assert.That(normal).IsEqualTo((SplitCorner, SplitCorner));
        await Assert.That((contrasted.Item1, contrasted.Item2)).IsEqualTo((0.0, 0.0));
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(checkedContrast).IsSameReferenceAs(SystemColors.HighlightBrush);
    }

    /// <summary>Verifies the split menu item draws its parts, its popup and its text in the system colors, and its highlighted state in the highlight colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SplitMenuItemUsesTheSystemColors()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Label });
        var left = Find<Border>(item, "HighlightLeftBorder");
        var menuBorder = Find<Border>(item, MenuBorderName);
        var main = Find<Grid>(item, MainGridName);
        var normal = left.CornerRadius.TopLeft;

        var contrasted = InHighContrast(() => (left.CornerRadius.TopLeft, left.Background, Edge: menuBorder.BorderBrush, Fill: menuBorder.Background, Text: TextElement.GetForeground(main)));
        var highlighted = InHighContrast(() =>
        {
            SetHighlighted(item, true);
            return (Fill: left.Background, Text: TextElement.GetForeground(main));
        });

        await Assert.That(normal).IsEqualTo(SplitCorner);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(highlighted.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(highlighted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
    }

    /// <summary>Verifies the application menu item draws its border, its popup and its text in the system colors on the first and the second level, and its states in the highlight colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ApplicationMenuItemUsesTheSystemColors()
    {
        var top = Prepare(new RibbonApplicationMenuItem { Header = Label, IsChecked = true });
        var middle = new RibbonApplicationMenuItem { Header = Label };
        _ = middle.GetType().GetProperty(nameof(RibbonApplicationMenuItem.Level))!.GetSetMethod(true)!.Invoke(middle, [RibbonApplicationMenuItemLevel.Middle]);
        _ = Prepare(middle);
        var border = Find<Border>(top, nameof(Border));
        var popupBorder = Find<Border>(top, PopupBorderName);
        var overlay = Find<Border>(top, "PopupOverlayBorder");
        var checkMark = Find<System.Windows.Shapes.Path>(top, CheckMarkName);
        var arrow = Find<System.Windows.Shapes.Path>(top, "Arrow");
        var canvas = Find<Canvas>(top, BackgroundCanvasName);
        var main = Find<Grid>(middle, MainGridName);
        var scroll = Find<ScrollViewer>(middle, "PART_SubMenuScrollViewer");
        var normal = (border.CornerRadius.TopLeft, canvas.Visibility, checkMark.Data);

        var contrasted = InHighContrast(() =>
            (border.CornerRadius.TopLeft, Fill: border.Background, Edge: popupBorder.BorderBrush, Popup: popupBorder.Background, Overlay: overlay.Background, Mark: checkMark.Fill,
                checkMark.Data, Arrow: arrow.Fill, Text: TextElement.GetForeground(border), Lower: TextElement.GetForeground(main), Scroll: scroll.Foreground, canvas.Visibility));
        var highlighted = InHighContrast(() =>
        {
            top.MouseOverBackground = Brushes.Red;
            SetHighlighted(top, true);
            return (Fill: border.Background, Edge: border.BorderBrush, Text: TextElement.GetForeground(border), Arrow: arrow.Fill);
        });

        await Assert.That(normal.TopLeft).IsEqualTo(SplitCorner);
        await Assert.That(normal.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Popup).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Overlay).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Mark).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Data).IsNotSameReferenceAs(normal.Data);
        await Assert.That(contrasted.Arrow).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Lower).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.Scroll).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(contrasted.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(highlighted.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(highlighted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
        await Assert.That(highlighted.Arrow).IsSameReferenceAs(SystemColors.HighlightTextBrush);
    }

    /// <summary>Verifies the application split menu item draws its parts, its popup and its text in the system colors on every level, and its highlighted state in the highlight colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ApplicationSplitMenuItemUsesTheSystemColors()
    {
        var top = Prepare(new RibbonApplicationSplitMenuItem { Header = Label });
        var sub = new RibbonApplicationSplitMenuItem { Header = Label };
        _ = sub.GetType().GetProperty(nameof(RibbonApplicationSplitMenuItem.Level))!.GetSetMethod(true)!.Invoke(sub, [RibbonApplicationMenuItemLevel.Sub]);
        _ = Prepare(sub);
        var left = Find<Border>(top, "HighlightLeftBorder");
        var popupBorder = Find<Border>(top, PopupBorderName);
        var overlay = Find<Border>(top, "PopupOverlayBorder");
        var main = Find<Grid>(top, MainGridName);
        var subBorder = Find<Border>(sub, MenuBorderName);
        var normal = left.CornerRadius.TopLeft;

        var contrasted = InHighContrast(() =>
            (left.CornerRadius.TopLeft, left.Background, Edge: popupBorder.BorderBrush, Fill: popupBorder.Background, Overlay: overlay.Background, Text: TextElement.GetForeground(main),
                SubEdge: subBorder.BorderBrush, SubFill: subBorder.Background));
        var highlighted = InHighContrast(() =>
        {
            SetHighlighted(top, true);
            return (Fill: left.Background, Text: TextElement.GetForeground(main));
        });

        await Assert.That(normal).IsEqualTo(SplitCorner);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(contrasted.Overlay).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(contrasted.SubEdge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.SubFill).IsSameReferenceAs(SystemColors.MenuBrush);
        await Assert.That(highlighted.Fill).IsSameReferenceAs(SystemColors.HighlightBrush);
        await Assert.That(highlighted.Text).IsSameReferenceAs(SystemColors.HighlightTextBrush);
    }

    /// <summary>Verifies the application menu draws its popup, its panes and its button in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ApplicationMenuUsesTheSystemColors()
    {
        var menu = Prepare(new RibbonApplicationMenu { Label = Label });
        var popupBorder = Find<Border>(menu, PopupBorderName);
        var header = Find<Border>(menu, "HeaderBorder");
        var mainPane = Find<Border>(menu, "MainPaneBorder");
        var divider = Find<Border>(menu, "VerticalBorder");
        var footer = Find<Border>(menu, "FooterBorder");
        var outer = Find<Grid>(menu, "OuterGrid");
        var canvas = Find<Canvas>(menu, BackgroundCanvasName);
        var toggle = Find<RibbonToggleButton>(menu, "PART_ToggleButton");
        _ = toggle.ApplyTemplate();
        var buttonBorder = (Border)toggle.Template!.FindName(OuterBorderName, toggle)!;
        var arrow = (System.Windows.Shapes.Path)toggle.Template.FindName("DownArrow", toggle)!;
        var normal = (popupBorder.CornerRadius.TopLeft, mainPane.Background, buttonBorder.CornerRadius.TopRight);

        var contrasted = InHighContrast(() =>
            (popupBorder.CornerRadius.TopLeft, Edge: popupBorder.BorderBrush, Fill: popupBorder.Background, Header: header.BorderBrush, Pane: mainPane.Background, Divider: divider.BorderBrush,
                Footer: footer.BorderBrush, Text: TextElement.GetForeground(outer), canvas.Visibility, Button: buttonBorder.Background, ButtonCorner: buttonBorder.CornerRadius.TopRight,
                Arrow: arrow.Fill));

        await Assert.That(normal.TopLeft).IsEqualTo(SplitCorner);
        await Assert.That(normal.TopRight).IsEqualTo(SplitCorner);
        await Assert.That(contrasted.TopLeft).IsEqualTo(0);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Header).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Pane).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(normal.Background).IsNotSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Divider).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(contrasted.Footer).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(contrasted.Button).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.ButtonCorner).IsEqualTo(0);
        await Assert.That(contrasted.Arrow).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
    }

    /// <summary>Verifies the filter menu button takes the colors of the window in high contrast, and its popup the colors of the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterMenuButtonUsesTheSystemColors()
    {
        var button = Prepare(new RibbonFilterMenuButton());
        var menuBorder = Find<Border>(button, MenuBorderName);
        var normal = button.Background;

        var contrasted = InHighContrast(() => (button.Background, button.Foreground, menuBorder.BorderBrush, Fill: menuBorder.Background));

        await Assert.That(normal).IsNotSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(contrasted.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(contrasted.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(contrasted.BorderBrush).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(contrasted.Fill).IsSameReferenceAs(SystemColors.MenuBrush);
    }

    /// <summary>Verifies the tab header items control has no background under high contrast.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TabHeaderItemsControlHasNoBackground()
    {
        var control = Prepare(new RibbonTabHeaderItemsControl { Background = Brushes.Red });
        var border = Find<Border>(control, MainBorderName);
        var normal = border.Background;

        var contrasted = InHighContrast(() => border.Background);

        await Assert.That(normal).IsSameReferenceAs(Brushes.Red);
        await Assert.That(contrasted).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies the contextual tab group draws its header in the colors of a window caption under high contrast.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContextualTabGroupUsesTheCaptionColors()
    {
        var group = Prepare(new RibbonContextualTabGroup { Header = Label, Background = Brushes.Red });
        var outer = Find<Border>(group, OuterBorderName);
        var inner = Find<Border>(group, ContextualGroupInnerBorderName);
        var normal = (Outer: outer.Background, Corners: outer.CornerRadius, InnerFill: inner.Background);

        var contrasted = InHighContrast(() => (Outer: outer.Background, Border: outer.BorderBrush, Corners: outer.CornerRadius, InnerFill: inner.Background, Text: TextElement.GetForeground(group)));

        await Assert.That(normal.Outer).IsSameReferenceAs(Brushes.Red);
        CornerRadius upperCorners = new(GroupCorner, GroupCorner, 0, 0);
        await Assert.That(normal.Corners).IsEqualTo(upperCorners);
        await Assert.That(normal.InnerFill).IsTypeOf<RadialGradientBrush>();
        await Assert.That(contrasted.Outer).IsSameReferenceAs(SystemColors.ActiveCaptionBrush);
        await Assert.That(contrasted.Border).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Corners).IsEqualTo(default(CornerRadius));
        await Assert.That(contrasted.InnerFill).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.Text).IsSameReferenceAs(SystemColors.ActiveCaptionTextBrush);
    }

    /// <summary>Verifies the ribbon draws its background, its borders, its popup and the lines beside its toolbar in the system colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RibbonUsesTheSystemColors()
    {
        var ribbon = Prepare(new System.Windows.Controls.Ribbon.Ribbon());
        var background = Find<Border>(ribbon, "BackgroundBorder");
        var groups = Find<Border>(ribbon, "groupsBorder");
        var bottom = Find<Border>(ribbon, "QatBottomHost");
        var titleBar = Find<Border>(ribbon, "titleBarBackground");
        var popupBorder = Find<Border>(ribbon, "CollapsedPopupBackgroundBorder");
        var popup = Find<Popup>(ribbon, "PART_ITEMSPRESENTERPOPUP");
        var left = Find<Border>(ribbon, "QatTopHostLeftBorder");
        var right = Find<Border>(ribbon, "QatTopHostRightBorder");
        var normalBackground = background.Background;
        var normalHeight = groups.Height;
        var normalLight = groups.Background is LinearGradientBrush;
        var normalWidth = left.Width;

        var contrasted = InHighContrast(() => (
            background.Background,
            Edge: background.BorderBrush,
            Groups: groups.Background,
            GroupsEdge: groups.BorderBrush,
            GroupsHeight: groups.Height,
            Bottom: bottom.BorderBrush,
            TitleBar: titleBar.Background,
            TitleBarEdge: titleBar.BorderBrush,
            Popup: popupBorder.Background,
            Animation: popup.PopupAnimation,
            Left: (left.Width, left.BorderThickness, left.CornerRadius, left.Background, left.Margin),
            Right: (right.Width, right.BorderThickness, right.CornerRadius, right.Background, right.Margin)));
        var (leftWidth, leftThickness, leftCorners, leftFill, leftMargin) = contrasted.Left;
        var (rightWidth, rightThickness, rightCorners, rightFill, rightMargin) = contrasted.Right;

        await Assert.That(normalBackground).IsSameReferenceAs(ribbon.Background);
        await Assert.That(normalHeight).IsEqualTo(GroupsHeight);
        await Assert.That(normalLight).IsTrue();
        await Assert.That(normalWidth).IsEqualTo(QuickAccessToolBarBorderWidth);
        await Assert.That(contrasted.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Edge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Groups).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.GroupsEdge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.GroupsHeight).IsEqualTo(HighContrastGroupsHeight);
        await Assert.That(contrasted.Bottom).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.TitleBar).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(contrasted.TitleBarEdge).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(contrasted.Popup).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(contrasted.Animation).IsEqualTo(PopupAnimation.None);
        await Assert.That(leftWidth).IsEqualTo(1);
        await Assert.That(leftThickness).IsEqualTo(default(Thickness));
        await Assert.That(leftCorners).IsEqualTo(default(CornerRadius));
        await Assert.That(leftFill).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(leftMargin).IsEqualTo(HighContrastLeftMargin);
        await Assert.That(rightWidth).IsEqualTo(1);
        await Assert.That(rightThickness).IsEqualTo(default(Thickness));
        await Assert.That(rightCorners).IsEqualTo(default(CornerRadius));
        await Assert.That(rightFill).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(rightMargin).IsEqualTo(HighContrastRightMargin);
    }

    /// <summary>Makes a menu item highlighted, the way a selection does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is highlighted.</param>
    private static void SetHighlighted(RibbonMenuItem item, bool value) =>
        typeof(MenuItem).GetMethod("SetHighlight", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(item, [value]);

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
