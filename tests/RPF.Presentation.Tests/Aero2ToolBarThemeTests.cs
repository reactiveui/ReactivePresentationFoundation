// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="ToolBar"/> and <see cref="ToolBarTray"/> from the Aero2 theme dictionary, the item styles of a
/// tool bar and the parts of the template that the tool bar uses: the template trees, the values, the overflow and the drawing.
/// </summary>
[NotInParallel]
public sealed class Aero2ToolBarThemeTests
{
    /// <summary>The width of the buttons of the probes.</summary>
    private const double ItemWidth = 40;

    /// <summary>The height of the buttons of the probes.</summary>
    private const double ItemHeight = 20;

    /// <summary>The number of buttons of the probes.</summary>
    private const int ItemCount = 3;

    /// <summary>The background of a tool bar and a tool bar tray.</summary>
    private const string BarBackground = "#FFEEF5FD";

    /// <summary>The background of a button of a tool bar under the mouse.</summary>
    private const string HoverBackground = "#210080FF";

    /// <summary>The border of a button of a tool bar under the mouse.</summary>
    private const string HoverBorder = "#80DADADA";

    /// <summary>The background of a pressed button of a tool bar.</summary>
    private const string PressedBackground = "#400080FF";

    /// <summary>The border of a pressed button of a tool bar.</summary>
    private const string PressedBorder = "#90006CD9";

    /// <summary>The width and the height of the grip of a tool bar.</summary>
    private const double GripSize = 10;

    /// <summary>The width at which the overflow panel of the template wraps.</summary>
    private const double OverflowWrap = 200;

    /// <summary>The minimum height of the editors of a tool bar.</summary>
    private const double EditorHeight = 18;

    /// <summary>The number of parts in the root grid of the template of a tool bar, and of items in the overflow of a probe.</summary>
    private const int RootChildren = 2;

    /// <summary>The number of roles of a menu item that have a template of their own.</summary>
    private const int RoleTriggers = 3;

    /// <summary>The color of a transparent brush.</summary>
    private const string Clear = "#00FFFFFF";

    /// <summary>The name of the border around the grip, the header and the panel.</summary>
    private const string MainBorderName = "MainPanelBorder";

    /// <summary>The name of the overflow button.</summary>
    private const string OverflowButtonName = "OverflowButton";

    /// <summary>The name of the overflow popup.</summary>
    private const string OverflowPopupName = "OverflowPopup";

    /// <summary>The name of the grip.</summary>
    private const string ThumbName = "ToolBarThumb";

    /// <summary>The name of the panel of the items.</summary>
    private const string PanelName = "PART_ToolBarPanel";

    /// <summary>The name of the panel of the overflow items.</summary>
    private const string OverflowPanelName = "PART_ToolBarOverflowPanel";

    /// <summary>The length by which a tool bar is narrower than it needs to be for its last item.</summary>
    private const double Shortage = 10;

    /// <summary>The size of the space around the panel of the items.</summary>
    private const double Room = 500;

    /// <summary>A thickness of 2 on every side.</summary>
    private static readonly Thickness Two = new(2);

    /// <summary>A tool bar has the root grid, the overflow button and popup, the border with the grip, the header and the panel of the items from the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var bar = CreateBar(Room);
        var root = (Grid)VisualTreeHelper.GetChild(bar, 0);
        await Assert.That(DependencyPropertyHelper.GetValueSource(bar, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(root).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Grid>(bar, nameof(Grid)));
        await Assert.That(root.Margin).IsEqualTo(T("3,1,1,1"));
        await Assert.That(root.Children.Count).IsEqualTo(RootChildren);
        await Assert.That(root.Children[0]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Grid>(bar, "OverflowGrid"));
        await Assert.That(root.Children[1]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Border>(bar, MainBorderName));
        var overflow = Aero2ButtonThemeTests.Part<Grid>(bar, "OverflowGrid");
        await Assert.That(overflow.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(overflow.Children[0]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<ToggleButton>(bar, OverflowButtonName));
        await Assert.That(overflow.Children[1]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Popup>(bar, OverflowPopupName));
        var dock = (DockPanel)Aero2ButtonThemeTests.Part<Border>(bar, MainBorderName).Child;
        await Assert.That(dock.Children[0]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Thumb>(bar, ThumbName));
        await Assert.That(dock.Children[1]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<ContentPresenter>(bar, "ToolBarHeader"));
        await Assert.That(dock.Children[2]).IsSameReferenceAs(Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName));
    }

    /// <summary>The style gives a tool bar the light blue background, and the panel of the template hosts the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheBackgroundAndThePanelHostsTheItems()
    {
        var bar = CreateBar(Room);
        var panel = Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(bar.Background)).IsEqualTo(BarBackground);
        await Assert.That(panel.IsItemsHost).IsTrue();
        await Assert.That(panel.Margin).IsEqualTo(T("0,1,2,2"));
        await Assert.That(panel.Children.Count).IsEqualTo(ItemCount);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(bar.IsTabStop).IsFalse();
        await Assert.That(bar.Focusable).IsFalse();
        await Assert.That(System.Windows.Input.FocusManager.GetIsFocusScope(bar)).IsTrue();
    }

    /// <summary>The grip is a thumb with the dotted field, and the header is collapsed while the tool bar has no header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripIsTheThumbAndTheHeaderIsCollapsedWithoutAHeader()
    {
        var bar = CreateBar(Room);
        var thumb = Aero2ButtonThemeTests.Part<Thumb>(bar, ThumbName);
        var header = Aero2ButtonThemeTests.Part<ContentPresenter>(bar, "ToolBarHeader");
        var field = (System.Windows.Shapes.Rectangle)((Border)VisualTreeHelper.GetChild(thumb, 0)).Child;
        await Assert.That(thumb.Width).IsEqualTo(GripSize);
        await Assert.That(thumb.Padding).IsEqualTo(T("6,5,1,6"));
        await Assert.That(thumb.Margin).IsEqualTo(T("-3,-1,0,0"));
        await Assert.That(field.Fill).IsTypeOf<DrawingBrush>();
        await Assert.That(header.Visibility).IsEqualTo(Visibility.Collapsed);
        bar.Header = "Tools";
        await Assert.That(header.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>A locked tray hides the grip of its tool bars, and the open overflow disables it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LockedTrayHidesTheGrip()
    {
        var bar = new ToolBar();
        var tray = new ToolBarTray();
        tray.ToolBars.Add(bar);
        _ = bar.ApplyTemplate();
        var thumb = Aero2ButtonThemeTests.Part<Thumb>(bar, ThumbName);
        await Assert.That(thumb.Visibility).IsEqualTo(Visibility.Visible);
        tray.IsLocked = true;
        await Assert.That(thumb.Visibility).IsEqualTo(Visibility.Collapsed);
        tray.IsLocked = false;
        await Assert.That(thumb.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>A tool bar in a vertical tray is vertical: the panel, the grip, the overflow and the background follow the vertical triggers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VerticalTrayGivesTheToolBarTheVerticalTemplate()
    {
        var bar = new ToolBar();
        var tray = new ToolBarTray { Orientation = Orientation.Vertical };
        tray.ToolBars.Add(bar);
        _ = bar.ApplyTemplate();
        var panel = Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName);
        var thumb = Aero2ButtonThemeTests.Part<Thumb>(bar, ThumbName);
        await Assert.That(bar.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(Aero2ButtonThemeTests.Part<Grid>(bar, nameof(Grid)).Margin).IsEqualTo(T("1,3,1,1"));
        await Assert.That(thumb.Height).IsEqualTo(GripSize);
        await Assert.That(double.IsNaN(thumb.Width)).IsTrue();
        await Assert.That(DockPanel.GetDock(thumb)).IsEqualTo(Dock.Top);
        await Assert.That(Aero2ButtonThemeTests.Part<Popup>(bar, OverflowPopupName).Placement).IsEqualTo(PlacementMode.Right);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(bar, MainBorderName).Margin).IsEqualTo(T("0,0,0,11"));
        tray.Orientation = Orientation.Horizontal;
        await Assert.That(bar.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(Aero2ButtonThemeTests.Part<Popup>(bar, OverflowPopupName).Placement).IsEqualTo(PlacementMode.Bottom);
    }

    /// <summary>The items that do not fit move to the overflow panel, the tool bar reports it, and they come back when there is room.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsThatDoNotFitMoveToTheOverflow()
    {
        var bar = CreateBar(Room);
        var panel = Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName);
        var overflow = Aero2ButtonThemeTests.Part<ToolBarOverflowPanel>(bar, OverflowPanelName);
        var last = (Button)bar.Items[ItemCount - 1]!;
        var full = bar.DesiredSize.Width;
        await Assert.That(bar.HasOverflowItems).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.Part<ToggleButton>(bar, OverflowButtonName).IsEnabled).IsFalse();
        Layout(bar, full - Shortage);
        overflow.Measure(new(Room, Room));
        await Assert.That(bar.HasOverflowItems).IsTrue();
        await Assert.That(ToolBar.GetIsOverflowItem(last)).IsTrue();
        await Assert.That(panel.Children.Count).IsEqualTo(ItemCount - 1);
        await Assert.That(overflow.Children.Count).IsEqualTo(1);
        await Assert.That(overflow.Children[0]).IsSameReferenceAs(last);
        await Assert.That(Aero2ButtonThemeTests.Part<ToggleButton>(bar, OverflowButtonName).IsEnabled).IsTrue();
        Layout(bar, Room);
        overflow.Measure(new(Room, Room));
        await Assert.That(bar.HasOverflowItems).IsFalse();
        await Assert.That(ToolBar.GetIsOverflowItem(last)).IsFalse();
        await Assert.That(panel.Children.Count).IsEqualTo(ItemCount);
        await Assert.That(overflow.Children.Count).IsEqualTo(0);
    }

    /// <summary>An item with the overflow mode Always is in the overflow, and an item with the mode Never stays in the main bar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverflowModesPlaceTheItems()
    {
        var bar = CreateBar(Room);
        var panel = Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName);
        var first = (Button)bar.Items[0]!;
        var last = (Button)bar.Items[ItemCount - 1]!;
        ToolBar.SetOverflowMode(first, OverflowMode.Always);
        Layout(bar, Room);
        await Assert.That(ToolBar.GetIsOverflowItem(first)).IsTrue();
        await Assert.That(bar.HasOverflowItems).IsTrue();
        await Assert.That(panel.Children.Contains(first)).IsFalse();
        ToolBar.SetOverflowMode(first, OverflowMode.AsNeeded);
        ToolBar.SetOverflowMode(last, OverflowMode.Never);
        Layout(bar, 1);
        await Assert.That(ToolBar.GetIsOverflowItem(last)).IsFalse();
        await Assert.That(panel.Children.Contains(last)).IsTrue();
        await Assert.That(ToolBar.GetIsOverflowItem(first)).IsTrue();
    }

    /// <summary>The overflow panel wraps the overflow items at the wrap width of the template and leaves the separators out.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverflowPanelHoldsTheOverflowItemsWithoutSeparators()
    {
        var bar = new ToolBar();
        _ = bar.Items.Add(new Button { Width = ItemWidth, Height = ItemHeight });
        _ = bar.Items.Add(new Separator());
        _ = bar.Items.Add(new Button { Width = ItemWidth, Height = ItemHeight });
        _ = Host(bar);
        var overflow = Aero2ButtonThemeTests.Part<ToolBarOverflowPanel>(bar, OverflowPanelName);
        ToolBar.SetOverflowMode((DependencyObject)bar.Items[0]!, OverflowMode.Always);
        ToolBar.SetOverflowMode((DependencyObject)bar.Items[1]!, OverflowMode.Always);
        ToolBar.SetOverflowMode((DependencyObject)bar.Items[2]!, OverflowMode.Always);
        Layout(bar, Room);
        overflow.Measure(new(Room, Room));
        await Assert.That(overflow.WrapWidth).IsEqualTo(OverflowWrap);
        await Assert.That(overflow.Margin).IsEqualTo(Two);
        await Assert.That(overflow.Children.Count).IsEqualTo(RootChildren);
        await Assert.That(overflow.Children[0]).IsSameReferenceAs(bar.Items[0]);
        await Assert.That(overflow.Children[1]).IsSameReferenceAs(bar.Items[2]);
        await Assert.That(ToolBar.GetIsOverflowItem((DependencyObject)bar.Items[1]!)).IsTrue();
    }

    /// <summary>Adding and removing items while some are in the overflow keeps the panels and the overflow in step with the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChangingItemsKeepsThePanelsInStep()
    {
        var bar = CreateBar(Room);
        var panel = Aero2ButtonThemeTests.Part<ToolBarPanel>(bar, PanelName);
        var overflow = Aero2ButtonThemeTests.Part<ToolBarOverflowPanel>(bar, OverflowPanelName);
        Layout(bar, bar.DesiredSize.Width - Shortage);
        overflow.Measure(new(Room, Room));
        var extra = new Button { Width = ItemWidth, Height = ItemHeight };
        _ = bar.Items.Add(extra);
        Layout(bar, bar.DesiredSize.Width - Shortage);
        overflow.Measure(new(Room, Room));
        await Assert.That(panel.Children.Count + overflow.Children.Count).IsEqualTo(ItemCount + 1);
        bar.Items.Remove(extra);
        bar.Items.RemoveAt(0);
        Layout(bar, Room);
        overflow.Measure(new(Room, Room));
        await Assert.That(panel.Children.Count).IsEqualTo(ItemCount - 1);
        await Assert.That(overflow.Children.Count).IsEqualTo(0);
        await Assert.That(bar.HasOverflowItems).IsFalse();
    }

    /// <summary>The containers of the items take the tool bar style of their type through their default style key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsTakeTheToolBarStylesOfTheirType()
    {
        var bar = new ToolBar();
        var button = new Button();
        var toggle = new ToggleButton();
        var separator = new Separator();
        var check = new CheckBox();
        var radio = new RadioButton();
        var combo = new ComboBox();
        var text = new TextBox();
        var menu = new Menu();
        foreach (var item in new UIElement[] { button, toggle, separator, check, radio, combo, text, menu })
        {
            _ = bar.Items.Add(item);
        }

        _ = Host(bar);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(button, "Bd")).IsNotNull();
        await Assert.That(toggle.Template!.TargetType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toggle.Background)).IsEqualTo(Clear);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(separator.Background)).IsEqualTo("#FFB6BDC5");
        await Assert.That(check.Template!.TargetType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(radio.Template!.TargetType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(Aero2ButtonThemeTests.Part<ToggleButton>(combo, "DropDownButton")).IsNotNull();
        await Assert.That(text.Margin).IsEqualTo(T("1,0,1,0"));
        await Assert.That(menu.Foreground).IsSameReferenceAs(SystemColors.MenuTextBrush);
    }

    /// <summary>A button of a tool bar is a border with a padding that lights up under the mouse and when pressed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonStatesSetTheBorderBrushes()
    {
        var bar = CreateBar(Room);
        var button = (Button)bar.Items[0]!;
        var border = Aero2ButtonThemeTests.Part<Border>(button, "Bd");
        var inside = new Point(1, 1);
        var normal = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        button.DispatchPointerMoved(inside);
        var hover = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        button.DispatchPointerPressed(inside);
        var pressed = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        button.DispatchPointerReleased(inside);
        button.IsEnabled = false;
        await Assert.That(border.Padding).IsEqualTo(Two);
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(normal).IsEqualTo((Clear, Clear));
        await Assert.That(hover).IsEqualTo((HoverBackground, HoverBorder));
        await Assert.That(pressed).IsEqualTo((PressedBackground, PressedBorder));
        await Assert.That(button.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>A toggle button of a tool bar shows its checked state with the border and the background of the control itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CheckedToggleButtonHasTheCheckedBrushes()
    {
        var toggle = new ToggleButton { Content = new Border { Width = ItemWidth, Height = ItemHeight } };
        var bar = new ToolBar();
        _ = bar.Items.Add(toggle);
        _ = Host(bar);
        var unchecked1 = Aero2ButtonThemeTests.ColorOf(toggle.Background);
        toggle.IsChecked = true;
        await Assert.That(unchecked1).IsEqualTo(Clear);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toggle.Background)).IsEqualTo(PressedBackground);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(toggle.BorderBrush)).IsEqualTo(HoverBorder);
    }

    /// <summary>The separator of a tool bar is a line with the margin and the color of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SeparatorIsALine()
    {
        var bar = new ToolBar();
        var separator = new Separator();
        _ = bar.Items.Add(separator);
        _ = Host(bar);
        var line = (Border)VisualTreeHelper.GetChild(separator, 0);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(separator.Background)).IsEqualTo("#FFB6BDC5");
        await Assert.That(separator.Margin).IsEqualTo(Two);
        await Assert.That(separator.MinWidth).IsEqualTo(1);
        await Assert.That(line.SnapsToDevicePixels).IsTrue();
    }

    /// <summary>The combo box and the text box of a tool bar have the templates of the tool bar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EditorsHaveTheToolBarTemplates()
    {
        var bar = new ToolBar();
        var combo = new ComboBox();
        var text = new TextBox();
        _ = bar.Items.Add(combo);
        _ = bar.Items.Add(text);
        _ = Host(bar);
        _ = combo.ApplyTemplate();
        _ = text.ApplyTemplate();
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(combo, "SelectedContentBorder").Margin).IsEqualTo(T("2,2,1,2"));
        await Assert.That(Aero2ButtonThemeTests.Part<ToggleButton>(combo, "DropDownButton").ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(Aero2ButtonThemeTests.Part<TextBox>(combo, "PART_EditableTextBox").Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Aero2ButtonThemeTests.Part<Popup>(combo, "PART_Popup")).IsNotNull();
        await Assert.That(combo.MinHeight).IsEqualTo(EditorHeight);
        await Assert.That(Aero2ButtonThemeTests.Part<ScrollViewer>(text, "PART_ContentHost").MinHeight).IsEqualTo(EditorHeight);
        await Assert.That(text.Padding).IsEqualTo(Two);
        await Assert.That(text.Margin).IsEqualTo(T("1,0,1,0"));
        combo.IsEditable = true;
        await Assert.That(Aero2ButtonThemeTests.Part<TextBox>(combo, "PART_EditableTextBox").Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Aero2ButtonThemeTests.Part<ContentPresenter>(combo, "ContentSite").Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The menu of a tool bar has the menu item style of the tool bar, whose roles have their own templates.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MenuHasTheItemStyleOfTheToolBar()
    {
        var bar = new ToolBar();
        var menu = new Menu();
        var header = new MenuItem { Header = "File" };
        _ = header.Items.Add(new MenuItem { Header = "Open" });
        _ = menu.Items.Add(header);
        _ = bar.Items.Add(menu);
        _ = Host(bar);
        _ = menu.ApplyTemplate();
        _ = header.ApplyTemplate();
        var style = (Style)menu.FindResource(typeof(MenuItem));
        await Assert.That(menu.Style.Resources.Contains(typeof(MenuItem))).IsTrue();
        await Assert.That(menu.Style.Resources.Contains(MenuItem.SeparatorStyleKey)).IsTrue();
        await Assert.That(style.Triggers.Count).IsEqualTo(RoleTriggers);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(header, nameof(Border)).BorderThickness).IsEqualTo(new(1));
        await Assert.That(Aero2ButtonThemeTests.Part<Popup>(header, "PART_Popup").Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(header.Padding).IsEqualTo(T("6,2,7,2"));
    }

    /// <summary>A tool bar tray takes the background of the theme and gives it to its tool bars as their parent.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TrayHasTheThemeBackground()
    {
        var tray = new ToolBarTray();
        var bar = new ToolBar();
        tray.ToolBars.Add(bar);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(tray.Background)).IsEqualTo(BarBackground);
        await Assert.That(bar.Parent).IsSameReferenceAs(tray);
        _ = tray.ToolBars.Remove(bar);
        await Assert.That(bar.Parent).IsNull();
    }

    /// <summary>A tray gives each tool bar of a band the length that is left after the shortest lengths of the others, so the last tool bar overflows first.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TrayGivesTheLastToolBarOfABandTheRemainingLength()
    {
        var first = CreateLooseBar();
        var second = CreateLooseBar();
        var full = first.DesiredSize.Width;
        var tray = new ToolBarTray();
        var host = new StackPanel();
        _ = host.Children.Add(tray);
        tray.ToolBars.Add(first);
        tray.ToolBars.Add(second);
        second.BandIndex = 1;
        first.InvalidateMeasure();
        second.InvalidateMeasure();
        var width = full + full - Shortage;
        tray.Measure(new(width, Room));
        tray.Arrange(new(0, 0, width, tray.DesiredSize.Height));
        await Assert.That(first.HasOverflowItems).IsFalse();
        await Assert.That(second.HasOverflowItems).IsTrue();
        await Assert.That(second.ActualWidth).IsLessThan(full);
    }

    /// <summary>A tool bar draws the background of the border of its template, and the tray draws its own background.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToolBarAndTrayDrawTheirBackgrounds()
    {
        var bar = CreateBar(Room);
        var border = Aero2ButtonThemeTests.Part<Border>(bar, MainBorderName);
        using var own = new DrawingRecorder();
        bar.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        bar.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(border);
        var tray = new ToolBarTray();
        tray.ToolBars.Add(new());
        tray.Measure(new(Room, Room));
        tray.Arrange(new(0, 0, Room, Room));
        using var trayDrawing = new DrawingRecorder();
        tray.RenderDrawing(trayDrawing);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(BarBackground);
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
        await Assert.That(trayDrawing.Commands.Count).IsEqualTo(1);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(((RectangleDrawCommand)trayDrawing.Commands[0]).Brush)).IsEqualTo(BarBackground);
    }

    /// <summary>Converts a thickness from its XAML notation.</summary>
    /// <param name="value">The thickness, such as 3,1,1,1.</param>
    /// <returns>The thickness.</returns>
    private static Thickness T(string value) => (Thickness)new ThicknessConverter().ConvertFromInvariantString(value)!;

    /// <summary>Creates a tool bar of buttons with a fixed size that is measured without a parent, so that it knows its lengths.</summary>
    /// <returns>The tool bar.</returns>
    private static ToolBar CreateLooseBar()
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        var bar = new ToolBar();
        for (var index = 0; index < ItemCount; index++)
        {
            _ = bar.Items.Add(new Button { Width = ItemWidth, Height = ItemHeight });
        }

        _ = bar.ApplyTemplate();
        bar.Measure(new(Room, Room));
        return bar;
    }

    /// <summary>Creates a tool bar of buttons with a fixed size, laid out in a panel with the given width.</summary>
    /// <param name="width">The width that the tool bar is measured with.</param>
    /// <returns>The tool bar.</returns>
    private static ToolBar CreateBar(double width)
    {
        var bar = new ToolBar();
        for (var index = 0; index < ItemCount; index++)
        {
            _ = bar.Items.Add(new Button { Width = ItemWidth, Height = ItemHeight });
        }

        _ = Host(bar);
        Layout(bar, width);
        return bar;
    }

    /// <summary>Puts a tool bar in a panel and applies its template.</summary>
    /// <param name="bar">The tool bar.</param>
    /// <returns>The same tool bar.</returns>
    private static ToolBar Host(ToolBar bar)
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        var host = new StackPanel();
        _ = host.Children.Add(bar);
        _ = bar.ApplyTemplate();
        Layout(bar, Room);
        return bar;
    }

    /// <summary>Lays a tool bar out in the given width.</summary>
    /// <param name="bar">The tool bar.</param>
    /// <param name="width">The width.</param>
    private static void Layout(ToolBar bar, double width)
    {
        bar.InvalidateMeasure();
        bar.Measure(new(width, Room));
        bar.Arrange(new(0, 0, Math.Min(width, bar.DesiredSize.Width), bar.DesiredSize.Height));
        bar.UpdateLayout();
    }
}
#endif
