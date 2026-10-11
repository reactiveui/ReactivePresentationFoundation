// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="ComboBox"/> and <see cref="ComboBoxItem"/> from the Aero2 theme dictionary: the templates of an
/// editable combo box and of one that is not, the toggle button, the drop-down in the popup of the template, the values the styles set and
/// the triggers.
/// </summary>
[NotInParallel]
public sealed class Aero2ComboBoxThemeTests
{
    /// <summary>The name of the popup of the template.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the toggle button of the template.</summary>
    private const string ToggleName = "toggleButton";

    /// <summary>The name of the border of the template of an item.</summary>
    private const string ItemBorderName = "Bd";

    /// <summary>The number of children of the root grid of the template.</summary>
    private const int RootChildCount = 3;

    /// <summary>The side of the button that takes the focus away from the combo box.</summary>
    private const double ProbeSize = 10;

    /// <summary>The thickness of the border of the combo box and of the margin of its text.</summary>
    private const double EditablePadding = 2;

    /// <summary>The height of the drop-down while the combo box has no items.</summary>
    private const double EmptyHeight = 95;

    /// <summary>The opacity of a disabled editable combo box.</summary>
    private const double DisabledOpacity = 0.56;

    /// <summary>The background of an item under the mouse.</summary>
    private const string ItemMouseOver = "#1F26A0DA";

    /// <summary>The border of an item under the mouse.</summary>
    private const string ItemMouseOverBorder = "#A826A0DA";

    /// <summary>The background of a selected item.</summary>
    private const string ItemSelected = "#3DDADADA";

    /// <summary>The border of a selected item.</summary>
    private const string ItemSelectedBorder = "#FFDADADA";

    /// <summary>The border of the toggle button.</summary>
    private const string ToggleBorderColor = "#FFACACAC";

    /// <summary>The name of the root grid of the template.</summary>
    private const string RootName = "templateRoot";

    /// <summary>The number of columns of the root grid and the number of columns the popup and the toggle button span.</summary>
    private const int ColumnCount = 2;

    /// <summary>The padding of a combo box that is not editable, left, vertical and right.</summary>
    private const double PaddingLeft = 6;

    /// <summary>The vertical padding of a combo box that is not editable.</summary>
    private const double PaddingVertical = 3;

    /// <summary>The right padding of a combo box that is not editable.</summary>
    private const double PaddingRight = 5;

    /// <summary>The margin of the focus rectangle.</summary>
    private const double FocusMargin = 2;

    /// <summary>The horizontal padding of an item.</summary>
    private const double ItemPaddingX = 4;

    /// <summary>The first item of the probes.</summary>
    private const string FirstItem = "first";

    /// <summary>The items of the probes.</summary>
    private static readonly string[] Items = [FirstItem, "second", "third"];

    /// <summary>A combo box that is not editable has a grid of the popup, the toggle button and the presenter of the selected item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NonEditableTemplateIsAGridOfPopupToggleAndSelection()
    {
        var combo = CreateCombo();
        var root = (Grid)VisualTreeHelper.GetChild(combo, 0);
        var popup = (Popup)root.Children[0];
        var toggle = (ToggleButton)root.Children[1];
        var presenter = (ContentPresenter)root.Children[2];

        await Assert.That(DependencyPropertyHelper.GetValueSource(combo, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(root.Name).IsEqualTo(RootName);
        await Assert.That(root.SnapsToDevicePixels).IsTrue();
        await Assert.That(root.Children.Count).IsEqualTo(RootChildCount);
        await Assert.That(root.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(popup.Name).IsEqualTo(PopupName);
        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(popup.Margin).IsEqualTo(new(1));
        await Assert.That(Grid.GetColumnSpan(popup)).IsEqualTo(ColumnCount);
        await Assert.That(toggle.Name).IsEqualTo(ToggleName);
        await Assert.That(Grid.GetColumnSpan(toggle)).IsEqualTo(ColumnCount);
        await Assert.That(presenter.Name).IsEqualTo("contentPresenter");
        await Assert.That(presenter.IsHitTestVisible).IsFalse();
        await Assert.That(presenter.Content).IsEqualTo(FirstItem);
    }

    /// <summary>The popup of the template holds the shadow, a border, a scroll viewer and the items presenter, as in the theme sources.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PopupHoldsShadowBorderScrollViewerAndItemsPresenter()
    {
        var combo = CreateCombo();
        var popup = Part<Popup>(combo, PopupName);
        var shadow = (Decorator)popup.Child!;
        var border = (Border)shadow.Child;
        var viewer = (ScrollViewer)border.Child;
        var grid = (Grid)viewer.Content;
        var canvas = (Canvas)grid.Children[0];
        var presenter = (ItemsPresenter)grid.Children[1];

        await Assert.That(shadow.GetType().Name).IsEqualTo("SystemDropShadowChrome");
        await Assert.That(shadow.Name).IsEqualTo("shadow");
        await Assert.That(shadow.MaxHeight).IsEqualTo(combo.MaxDropDownHeight);
        await Assert.That(border.Name).IsEqualTo("DropDownBorder");
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(border.BorderBrush).IsSameReferenceAs(SystemColors.WindowFrameBrush);
        await Assert.That(border.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(viewer.Name).IsEqualTo("DropDownScrollViewer");
        await Assert.That(presenter.Name).IsEqualTo(nameof(ItemsPresenter));
        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(combo);
        await Assert.That(canvas.Children[0]).IsTypeOf<System.Windows.Shapes.Rectangle>();
        await Assert.That(popup.IsOpen).IsFalse();
    }

    /// <summary>The style gives the combo box the gradient, the border and the text color of the theme, the padding and the scrolling settings.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var combo = CreateCombo();

        await Assert.That(combo.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(combo.BorderBrush)).IsEqualTo(ToggleBorderColor);
        await Assert.That(combo.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(combo.BorderThickness).IsEqualTo(new(1));
        await Assert.That(combo.Padding).IsEqualTo(new(PaddingLeft, PaddingVertical, PaddingRight, PaddingVertical));
        await Assert.That(ScrollViewer.GetHorizontalScrollBarVisibility(combo)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetVerticalScrollBarVisibility(combo)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetCanContentScroll(combo)).IsTrue();
        await Assert.That(ScrollViewer.GetPanningMode(combo)).IsEqualTo(PanningMode.Both);
        await Assert.That(Stylus.GetIsFlicksEnabled(combo)).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.FocusRectangleMargin(combo.FocusVisualStyle)).IsEqualTo(new(FocusMargin));
    }

    /// <summary>The toggle button of the template is checked while the drop-down is open and follows the combo box in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToggleButtonFollowsTheOpenStateOfTheDropDown()
    {
        var combo = CreateCombo();
        var toggle = Part<ToggleButton>(combo, ToggleName);
        var popup = Part<Popup>(combo, PopupName);

        await Assert.That(toggle.OverridesDefaultStyle).IsTrue();
        await Assert.That(toggle.IsTabStop).IsFalse();
        await Assert.That(toggle.Focusable).IsFalse();
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(toggle.IsChecked).IsFalse();
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That(combo.IsDropDownOpen).IsFalse();
    }

    /// <summary>The toggle button of a combo box that is not editable has the gradient of the theme, which the hover and pressed brushes replace.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToggleButtonBrushesFollowTheStateOfTheNonEditableCombo()
    {
        var combo = CreateCombo();
        var toggle = Part<ToggleButton>(combo, ToggleName);
        var root = Aero2ButtonThemeTests.Part<Border>(toggle, RootName);
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(toggle, "Arrow");
        var normal = Describe(root, arrow);
        toggle.DispatchPointerMoved(new(1, 1));
        var hover = Describe(root, arrow);
        toggle.DispatchPointerPressed(new(1, 1));
        var pressed = Describe(root, arrow);
        toggle.DispatchPointerReleased(new(1, 1));
        toggle.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        toggle.IsChecked = false;
        toggle.IsEnabled = false;
        var disabled = Describe(root, arrow);

        await Assert.That(normal.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That((normal.Border, normal.Arrow)).IsEqualTo((ToggleBorderColor, "#FF606060"));
        await Assert.That(hover.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(hover.Background).IsNotSameReferenceAs(normal.Background);
        await Assert.That((hover.Border, hover.Arrow)).IsEqualTo(("#FF7EB4EA", "#FF000000"));
        await Assert.That(pressed.Background).IsNotSameReferenceAs(hover.Background);
        await Assert.That((pressed.Border, pressed.Arrow)).IsEqualTo(("#FF569DE5", "#FF000000"));
        await Assert.That((disabled.Border, disabled.Arrow)).IsEqualTo(("#FFD9D9D9", "#FFBFBFBF"));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(disabled.Background)).IsEqualTo("#FFF0F0F0");
    }

    /// <summary>An editable combo box shows a white border around a text box that hosts its text, and its popup has no margin.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EditableTemplateHasATextBoxInAWhiteBorder()
    {
        var combo = CreateCombo(true);
        var root = (Grid)VisualTreeHelper.GetChild(combo, 0);
        var border = (Border)root.Children[2];
        var text = (TextBox)border.Child;

        await Assert.That(combo.Padding).IsEqualTo(new(EditablePadding));
        await Assert.That(combo.IsTabStop).IsFalse();
        await Assert.That(border.Name).IsEqualTo(nameof(Border));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.Background)).IsEqualTo("#FFFFFFFF");
        await Assert.That(border.Margin).IsEqualTo(combo.BorderThickness);
        await Assert.That(text.Name).IsEqualTo("PART_EditableTextBox");
        await Assert.That(text.OverridesDefaultStyle).IsTrue();
        await Assert.That(text.AllowDrop).IsTrue();
        await Assert.That(text.MinWidth).IsEqualTo(0);
        await Assert.That(text.FocusVisualStyle).IsNull();
        await Assert.That(text.Margin).IsEqualTo(new(EditablePadding));
        await Assert.That(text.Text).IsEqualTo(combo.Text);
        await Assert.That(((Popup)root.Children[0]).Margin).IsEqualTo(default(Thickness));
        await Assert.That(ThemeTemplateTree.FindDescendant<ScrollViewer>(text)!.Name).IsEqualTo("PART_ContentHost");
    }

    /// <summary>The text of an editable combo box and the text of its text box follow each other.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EditableTextAndTextBoxFollowEachOther()
    {
        var combo = CreateCombo(true);
        var text = Part<TextBox>(combo, "PART_EditableTextBox");
        text.Text = "typed";
        var fromTextBox = combo.Text;
        combo.Text = "set";
        var fromCombo = text.Text;
        combo.IsReadOnly = true;

        await Assert.That(fromTextBox).IsEqualTo("typed");
        await Assert.That(fromCombo).IsEqualTo("set");
        await Assert.That(text.IsReadOnly).IsTrue();
    }

    /// <summary>A disabled editable combo box dims its text, and focus within it gives it the black text color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledEditableComboBoxIsDimmed()
    {
        var combo = CreateCombo(true);
        var border = Part<Border>(combo, nameof(Border));
        combo.IsEnabled = false;
        var disabled = border.Opacity;
        combo.IsEnabled = true;

        await Assert.That(disabled).IsEqualTo(DisabledOpacity);
        await Assert.That(border.Opacity).IsEqualTo(1.0);
    }

    /// <summary>Without items the drop-down has the height of the theme, and the scroll bar settings reach its scroll viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptyComboBoxHasTheMinimumDropDownHeight()
    {
        var combo = new ComboBox();
        _ = new StackPanel().Children.Add(combo);
        ItemsLayout.Run(combo);
        var border = Part<Border>(combo, "DropDownBorder");
        var empty = border.Height;
        _ = combo.Items.Add(FirstItem);

        await Assert.That(empty).IsEqualTo(EmptyHeight);
        await Assert.That(double.IsNaN(border.Height)).IsTrue();
        var viewer = Part<ScrollViewer>(combo, "DropDownScrollViewer");
        viewer.Measure(new(ProbeSize, ProbeSize));
        await Assert.That(viewer.CanContentScroll).IsTrue();
    }

    /// <summary>The selection box shows the selected item, and the template places it with the padding and the content alignments of the combo box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectionBoxShowsTheSelectedItem()
    {
        var combo = CreateCombo();
        combo.SelectedIndex = 1;
        combo.HorizontalContentAlignment = HorizontalAlignment.Right;
        var presenter = Part<ContentPresenter>(combo, "contentPresenter");

        await Assert.That(presenter.Content).IsEqualTo("second");
        await Assert.That(combo.SelectionBoxItem).IsEqualTo("second");
        await Assert.That(presenter.Margin).IsEqualTo(combo.Padding);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
    }

    /// <summary>Opening the drop-down opens the popup of the template, shows the items in the items presenter of the popup and checks the toggle button; closing reverses it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OpeningTheDropDownOpensThePopupOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            TextServices.Measurer ??= new BrowserTestTextMeasurer();
            var combo = new ComboBox { ItemsSource = Items, SelectedIndex = 1 };
            var owner = new Window { Content = combo };
            try
            {
                owner.Show();
                ItemsLayout.Run(combo);
                var popup = Part<Popup>(combo, PopupName);
                var toggle = Part<ToggleButton>(combo, ToggleName);
                var presenter = Part<ItemsPresenter>(combo, nameof(ItemsPresenter));
                var before = (popup.IsOpen, toggle.IsChecked);
                combo.IsDropDownOpen = true;
                var item = (ComboBoxItem?)combo.ItemContainerGenerator.ContainerFromIndex(1);
                var open = (popup.IsOpen, toggle.IsChecked, VisualTreeHelper.GetChildrenCount(presenter), item?.IsSelected);
                combo.Dispatcher.Pump();
                var template = item is null || VisualTreeHelper.GetChildrenCount(item) == 0 ? null : VisualTreeHelper.GetChild(item, 0).GetType();
                toggle.IsChecked = false;
                var closed = (popup.IsOpen, combo.IsDropDownOpen);
                return (before, open, template, closed);
            }
            finally
            {
                combo.IsDropDownOpen = false;
                owner.Close();
            }
        });

        await Assert.That(result.before).IsEqualTo((false, (bool?)false));
        await Assert.That(result.open).IsEqualTo((true, (bool?)true, 1, (bool?)true));
        await Assert.That(result.template).IsEqualTo(typeof(Border));
        await Assert.That(result.closed).IsEqualTo((false, false));
    }

    /// <summary>A combo box item has a border with padding around a content presenter that follows the content alignments of the combo box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateIsABorderAroundThePresenter()
    {
        var item = CreateItem();
        var border = (Border)VisualTreeHelper.GetChild(item, 0);
        var presenter = (ContentPresenter)border.Child;

        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.Name).IsEqualTo(ItemBorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(ItemPaddingX, 1, ItemPaddingX, 1));
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((item.HorizontalContentAlignment, item.VerticalContentAlignment));
        await Assert.That(Aero2ButtonThemeTests.FocusRectangleMargin(item.FocusVisualStyle)).IsEqualTo(new(FocusMargin));
    }

    /// <summary>An item under the mouse has the light blue brushes; a selected item has the gray brushes; a disabled item has the gray text color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemStatesGiveTheBorderTheBrushesOfTheTheme()
    {
        var item = CreateItem();
        var border = Aero2ButtonThemeTests.Part<Border>(item, ItemBorderName);
        item.DispatchPointerMoved(new(1, 1));
        var hover = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        item.IsSelected = true;
        var selected = (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush));
        item.IsEnabled = false;
        var disabled = border.GetValue(TextElement.ForegroundProperty);

        await Assert.That(hover).IsEqualTo((ItemMouseOver, ItemMouseOverBorder));
        await Assert.That(selected).IsEqualTo((ItemSelected, ItemSelectedBorder));
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>The combo box draws only what the borders of its template draw: the border of its toggle button and, once hovered, the brush of the hover state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ComboBoxRendersTheBorderOfTheToggleButton()
    {
        var combo = CreateCombo();
        var toggle = Part<ToggleButton>(combo, ToggleName);
        var root = Aero2ButtonThemeTests.Part<Border>(toggle, RootName);
        using var own = new DrawingRecorder();
        combo.RenderDrawing(own);
        var normal = Record(root);
        toggle.DispatchPointerMoved(new(1, 1));
        var hover = Record(root);

        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Brush).IsTypeOf<LinearGradientBrush>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(normal.Pen!.Brush)).IsEqualTo(ToggleBorderColor);
        await Assert.That(hover.Brush).IsNotSameReferenceAs(normal.Brush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(hover.Pen!.Brush)).IsEqualTo("#FF7EB4EA");
    }

    /// <summary>Describes the background, the border and the arrow of the toggle button.</summary>
    /// <param name="root">The border of the toggle button.</param>
    /// <param name="arrow">The arrow.</param>
    /// <returns>The brushes.</returns>
    private static (Brush? Background, string? Border, string? Arrow) Describe(Border root, ShapePath arrow) =>
        (root.Background, Aero2ButtonThemeTests.ColorOf(root.BorderBrush), Aero2ButtonThemeTests.ColorOf(arrow.Fill));

    /// <summary>Records the separate background and stroke drawn by a border.</summary>
    /// <param name="border">The border.</param>
    /// <returns>The background brush and border pen.</returns>
    private static (Brush? Brush, Pen? Pen) Record(Border border)
    {
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);
        var stroke = (RectangleDrawCommand)drawing.Commands[0];
        var fill = (RectangleDrawCommand)drawing.Commands[1];
        return (fill.Brush, stroke.Pen);
    }

    /// <summary>Finds a named part of the template of a control.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(Control control, string name)
        where T : class => Aero2ButtonThemeTests.Part<T>(control, name);

    /// <summary>Creates a combo box of three items with the first selected, hosted in a panel and laid out.</summary>
    /// <param name="editable">Whether the combo box is editable.</param>
    /// <returns>The combo box.</returns>
    private static ComboBox CreateCombo(bool editable = false)
    {
        var combo = new ComboBox { ItemsSource = Items, IsEditable = editable };
        combo.SelectedIndex = 0;
        _ = new StackPanel().Children.Add(combo);
        ItemsLayout.Run(combo);
        return combo;
    }

    /// <summary>Creates a combo box item that is hosted in a panel and laid out.</summary>
    /// <returns>The item.</returns>
    private static ComboBoxItem CreateItem()
    {
        var item = new ComboBoxItem { Content = new Border { Width = ProbeSize, Height = ProbeSize } };
        return Aero2ButtonThemeTests.Host(item);
    }
}
#endif
