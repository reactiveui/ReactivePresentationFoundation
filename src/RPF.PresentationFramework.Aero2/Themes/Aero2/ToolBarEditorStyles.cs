// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for the combo boxes and the text boxes of a <see cref="ToolBar"/>, and the style of the
/// toggle button of the drop-down of the combo box.
/// </summary>
internal static class ToolBarEditorStyles
{
    /// <summary>The name of the background of a combo box.</summary>
    internal const string BackgroundName = "Background";

    /// <summary>The name of the border around the presenter of the selected item.</summary>
    internal const string SelectedContentBorderName = "SelectedContentBorder";

    /// <summary>The name of the presenter of the selected item.</summary>
    internal const string ContentSiteName = "ContentSite";

    /// <summary>The name of the border of a combo box and of a text box.</summary>
    internal const string BorderName = "Border";

    /// <summary>The name of the toggle button that opens the drop-down.</summary>
    internal const string DropDownButtonName = "DropDownButton";

    /// <summary>The name of the text box of an editable combo box.</summary>
    internal const string EditableTextBoxName = "PART_EditableTextBox";

    /// <summary>The name of the popup of the drop-down.</summary>
    internal const string PopupName = "PART_Popup";

    /// <summary>The name of the border of the drop-down.</summary>
    internal const string DropDownBorderName = "DropDownBorder";

    /// <summary>The name of the scroll viewer of the drop-down.</summary>
    internal const string DropDownScrollViewerName = "DropDownScrollViewer";

    /// <summary>The name of the rectangle that keeps the drop-down opaque.</summary>
    internal const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the border of the toggle button of the drop-down.</summary>
    internal const string ChromeName = "Chrome";

    /// <summary>The name of the arrow of the toggle button of the drop-down.</summary>
    internal const string ArrowName = "ArrowDownPath";

    /// <summary>The name of the group of the sizes of the columns of the combo box.</summary>
    private const string ButtonColumnGroup = "ComboBoxButton";

    /// <summary>The name of the presenter of the content of a text box.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The key of the style of the text box of an editable combo box, which the combo box styles add to the dictionary (U+00F0).</summary>
    private const string EditableTextBoxStyleKey = "ð";

    /// <summary>The number of columns that the parts of a combo box span.</summary>
    private const int SpannedColumns = 2;

    /// <summary>The padding of the editors of a tool bar.</summary>
    private const double EditorPadding = 2;

    /// <summary>The minimum height of the editors of a tool bar.</summary>
    private const double EditorMinHeight = 18;

    /// <summary>The width of the toggle button of the drop-down.</summary>
    private const double ChromeWidth = 13;

    /// <summary>The height of the drop-down while the combo box has no items.</summary>
    private const double EmptyDropDownHeight = 95;

    /// <summary>The data of the arrow of the toggle button of the drop-down.</summary>
    private const string ArrowData = "M 2.5 0 L 8.5 0 L 5.5 3 Z";

    /// <summary>The margin of the editors of a tool bar.</summary>
    private const string EditorMargin = "1,0";

    /// <summary>Adds the styles to the theme dictionary, with the keys of the tool bar.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var toggle = CreateToggleStyle(dictionary);
        dictionary.Add(ToolBarStyles.ComboToggleKey, toggle);
        dictionary.Add(ToolBar.ComboBoxStyleKey, CreateComboBoxStyle(dictionary, toggle));
        dictionary.Add(ToolBar.TextBoxStyleKey, CreateTextBoxStyle(dictionary));
    }

    /// <summary>Adds the setters that the styles of the combo box and the text box of a tool bar share.</summary>
    /// <param name="style">The style.</param>
    private static void AddEditorSetters(Style style)
    {
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ToolBarStyles.System(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ToolBarStyles.System(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(EditorMargin)));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, EditorMinHeight));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
    }

    /// <summary>Creates the trigger that sets the border or the background of a part of an editor, or of the editor.</summary>
    /// <param name="property">The property that activates the trigger.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="targets">The names of the parts whose border takes the border brush of the hover.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateHoverTrigger(DependencyProperty property, ResourceDictionary dictionary, params string[] targets)
    {
        var trigger = new Trigger { Property = property, Value = true };
        foreach (var target in targets)
        {
            trigger.Setters.Add(new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.HoverBorderKey], target));
        }

        return trigger;
    }

    /// <summary>Creates the style of the toggle button of the drop-down: an arrow in a narrow chrome that takes the colors of the tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateToggleStyle(ResourceDictionary dictionary)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(ArrowData));
        arrow.SetValue(Shape.FillProperty, Brushes.Black);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var chrome = new FrameworkElementFactory(typeof(Border), ChromeName);
        chrome.SetValue(Grid.ColumnProperty, 1);
        chrome.SetValue(FrameworkElement.WidthProperty, ChromeWidth);
        ThemeParts.TemplateBind(chrome, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(chrome, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(chrome, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        chrome.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        chrome.AppendChild(arrow);
        var body = new FrameworkElementFactory(typeof(ColumnDefinition));
        body.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var button = new FrameworkElementFactory(typeof(ColumnDefinition));
        button.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        button.SetValue(DefinitionBase.SharedSizeGroupProperty, ButtonColumnGroup);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        root.AppendChild(body);
        root.AppendChild(button);
        root.AppendChild(chrome);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Border.BorderBrushProperty, null, ChromeName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsMouseOverProperty, true), new(ToggleButton.IsCheckedProperty, false)],
            new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.HoverBackgroundKey], ChromeName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(ToggleButton.IsCheckedProperty, true, new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.PressedBorderKey], ChromeName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(ButtonBase.IsPressedProperty, true, new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.PressedBackgroundKey], ChromeName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Shape.FillProperty, dictionary[ToolBarStyles.DisabledBorderKey], ArrowName)));
        template.Triggers.Add(CreateHighContrastTrigger());

        // The sources add the condition that the accessibility switch of .NET Framework 4.7 is off, which is its default.
        var style = new Style(typeof(ToggleButton));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the trigger that gives the arrow and the border of the toggle button the color of the text while the high contrast setting is on.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateHighContrastTrigger()
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(SystemParametersProxy.CreateHighContrastBinding(), true));
        trigger.Conditions.Add(new(ThemeParts.CreateSelfBinding(UIElement.IsEnabledProperty), true));
        trigger.Setters.Add(new Setter(Shape.FillProperty, ToolBarStyles.System(SystemColors.ControlTextBrushKey), ArrowName));
        trigger.Setters.Add(new Setter(Border.BorderBrushProperty, ToolBarStyles.System(SystemColors.ControlTextBrushKey), ChromeName));
        return trigger;
    }

    /// <summary>Creates the style of a combo box of a tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <param name="toggle">The style of the toggle button of the drop-down.</param>
    /// <returns>The style.</returns>
    private static Style CreateComboBoxStyle(ResourceDictionary dictionary, Style toggle)
    {
        var style = new Style(typeof(ComboBox));
        AddEditorSetters(style);
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateComboBoxTemplate(dictionary, toggle)));
        style.Seal();
        return style;
    }

    /// <summary>Creates the template of a combo box of a tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <param name="toggle">The style of the toggle button of the drop-down.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateComboBoxTemplate(ResourceDictionary dictionary, Style toggle)
    {
        var inner = new FrameworkElementFactory(typeof(Grid));
        inner.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var body = new FrameworkElementFactory(typeof(ColumnDefinition));
        body.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var button = new FrameworkElementFactory(typeof(ColumnDefinition));
        button.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        button.SetValue(DefinitionBase.SharedSizeGroupProperty, ButtonColumnGroup);
        inner.AppendChild(body);
        inner.AppendChild(button);
        inner.AppendChild(CreateBackground());
        inner.AppendChild(CreateSelectedContent());
        inner.AppendChild(CreateBorder());
        inner.AppendChild(CreateDropDownButton(toggle));
        inner.AppendChild(CreateEditableBox((Style)dictionary[EditableTextBoxStyleKey]!));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.AppendChild(inner);
        root.AppendChild(CreatePopup(dictionary));
        var template = new ControlTemplate(typeof(ComboBox)) { VisualTree = root };
        AddComboBoxTriggers(template, dictionary);
        template.Seal();
        return template;
    }

    /// <summary>Creates the border that paints the background of a combo box.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBackground()
    {
        var background = new FrameworkElementFactory(typeof(Border), BackgroundName);
        ThemeParts.TemplateBind(background, Border.BackgroundProperty, Control.BackgroundProperty);
        return background;
    }

    /// <summary>Creates the border around the presenter of the selected item.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateSelectedContent()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentSiteName);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentProperty, ComboBox.SelectionBoxItemProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateProperty, ComboBox.SelectionBoxItemTemplateProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateSelectorProperty, ItemsControl.ItemTemplateSelectorProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), SelectedContentBorderName);
        border.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("2,2,1,2"));
        border.AppendChild(presenter);
        return border;
    }

    /// <summary>Creates the border that draws the outline of a combo box over both columns.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        border.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        return border;
    }

    /// <summary>Creates the toggle button that opens the drop-down.</summary>
    /// <param name="toggle">The style of the toggle button.</param>
    /// <returns>The factory of the toggle button.</returns>
    private static FrameworkElementFactory CreateDropDownButton(Style toggle)
    {
        var button = new FrameworkElementFactory(typeof(ToggleButton), DropDownButtonName);
        button.SetValue(Control.BorderBrushProperty, Brushes.White);
        button.SetValue(Control.BorderThicknessProperty, new Thickness(1));
        button.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        button.SetValue(FrameworkElement.StyleProperty, toggle);
        button.SetBinding(ToggleButton.IsCheckedProperty, ThemeParts.CreateTemplatedParentBinding(ComboBox.IsDropDownOpenProperty, BindingMode.TwoWay));
        return button;
    }

    /// <summary>Creates the text box of an editable combo box, which is collapsed until the combo box is editable.</summary>
    /// <param name="textBoxStyle">The style of the text box.</param>
    /// <returns>The factory of the text box.</returns>
    private static FrameworkElementFactory CreateEditableBox(Style textBoxStyle)
    {
        var text = new FrameworkElementFactory(typeof(TextBox), EditableTextBoxName);
        ThemeParts.TemplateBind(text, Control.PaddingProperty, Control.PaddingProperty);
        text.SetValue(FrameworkElement.MarginProperty, new Thickness(1, 1, 0, 1));
        text.SetValue(FrameworkElement.MinHeightProperty, EditorMinHeight);
        text.SetValue(FrameworkElement.StyleProperty, textBoxStyle);
        text.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        text.SetBinding(TextBoxBase.IsReadOnlyProperty, ThemeParts.CreateTemplatedParentBinding(ComboBox.IsReadOnlyProperty));
        text.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        return text;
    }

    /// <summary>Creates the popup of the drop-down, with its shadow, border, scroll viewer and items presenter.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreatePopup(ResourceDictionary dictionary)
    {
        var opaque = new FrameworkElementFactory(typeof(Rectangle), OpaqueRectName);
        opaque.SetBinding(FrameworkElement.HeightProperty, MenuStyles.CreateElementBinding(DropDownBorderName, FrameworkElement.ActualHeightProperty));
        opaque.SetBinding(FrameworkElement.WidthProperty, MenuStyles.CreateElementBinding(DropDownBorderName, FrameworkElement.ActualWidthProperty));
        opaque.SetBinding(Shape.FillProperty, MenuStyles.CreateElementBinding(DropDownBorderName, Border.BackgroundProperty));
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        canvas.AppendChild(opaque);
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), nameof(ItemsPresenter));
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(canvas);
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), DropDownScrollViewerName);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), DropDownBorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.BorderBrushProperty, dictionary[ToolBarStyles.PopupBorderKey]);
        border.AppendChild(viewer);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ToolBarStyles.ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        ThemeParts.TemplateBind(shadow, FrameworkElement.MinWidthProperty, FrameworkElement.ActualWidthProperty);
        ThemeParts.TemplateBind(shadow, FrameworkElement.MaxHeightProperty, ComboBox.MaxDropDownHeightProperty);
        shadow.AppendChild(border);

        // The sources bind IsOpen of the popup to IsDropDownOpen of the combo box. The combo box of this assembly opens and closes the popup itself.
        var popup = new FrameworkElementFactory(typeof(Popup), PopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        popup.AppendChild(shadow);
        return popup;
    }

    /// <summary>Adds the triggers of the template of a combo box of a tool bar.</summary>
    /// <param name="template">The template.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    private static void AddComboBoxTriggers(ControlTemplate template, ResourceDictionary dictionary)
    {
        var triggers = template.Triggers;
        var disabled = ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.GrayTextBrushKey)),
            new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.DisabledBackgroundKey], BackgroundName),
            new Setter(Grid.ColumnSpanProperty, SpannedColumns, BackgroundName),
            new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.DisabledBorderKey], BorderName));
        triggers.Add(disabled);
        triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsKeyboardFocusWithinProperty, true), new(ComboBox.IsDropDownOpenProperty, false), new(ComboBox.IsEditableProperty, false)],
            new Setter(Border.BackgroundProperty, ToolBarStyles.System(SystemColors.HighlightBrushKey), SelectedContentBorderName)));
        triggers.Add(ThemeParts.CreateTrigger(
            ComboBox.IsEditableProperty,
            true,
            new Setter(Control.BackgroundProperty, null, DropDownButtonName),
            new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, ContentSiteName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, EditableTextBoxName)));
        triggers.Add(CreateComboHoverTrigger(UIElement.IsMouseOverProperty, dictionary));
        triggers.Add(CreateComboHoverTrigger(UIElement.IsKeyboardFocusWithinProperty, dictionary));
        triggers.Add(ToolBarStyles.CreateShadowTrigger(PopupName));
        triggers.Add(ThemeParts.CreateTrigger(ItemsControl.HasItemsProperty, false, new Setter(FrameworkElement.MinHeightProperty, EmptyDropDownHeight, DropDownBorderName)));
        triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ItemsControl.IsGroupingProperty, true), new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false)],
            new Setter(ScrollViewer.CanContentScrollProperty, false)));
        triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsKeyboardFocusWithinProperty, true), new(ComboBox.IsDropDownOpenProperty, false), new(ComboBox.IsEditableProperty, false)],
            new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.HighlightTextBrushKey))));
        triggers.Add(ThemeParts.CreateTrigger(
            ComboBox.IsEditableProperty,
            true,
            new Setter(Control.PaddingProperty, new Thickness(EditorPadding)),
            new Setter(Control.IsTabStopProperty, false)));
        var scrolling = new Trigger { SourceName = DropDownScrollViewerName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, MenuStyles.CreateElementBinding(DropDownScrollViewerName, ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, MenuStyles.CreateElementBinding(DropDownScrollViewerName, ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        triggers.Add(scrolling);
    }

    /// <summary>Creates the trigger of a combo box that has the mouse or the keyboard focus: the border of the toggle button and of the combo box light up.</summary>
    /// <param name="property">The property that activates the trigger.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateComboHoverTrigger(DependencyProperty property, ResourceDictionary dictionary) =>
        ThemeParts.CreateTrigger(
            property,
            true,
            new Setter(Control.BorderBrushProperty, dictionary[ToolBarStyles.HoverBorderKey], DropDownButtonName),
            new Setter(Control.BackgroundProperty, dictionary[ToolBarStyles.HoverBackgroundKey], DropDownButtonName),
            new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.HoverBorderKey], BorderName));

    /// <summary>Creates the style of a text box of a tool bar: a border around the scroll viewer that hosts the text.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateTextBoxStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(TextBox));
        AddEditorSetters(style);
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(EditorPadding)));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        var host = new FrameworkElementFactory(typeof(ScrollViewer), ContentHostName);
        host.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        host.SetValue(FrameworkElement.MinHeightProperty, EditorMinHeight);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(host);
        var template = new ControlTemplate(typeof(TextBox)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.GrayTextBrushKey)),
            new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.DisabledBackgroundKey], BorderName),
            new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.DisabledBorderKey], BorderName)));
        template.Triggers.Add(CreateHoverTrigger(UIElement.IsMouseOverProperty, dictionary, BorderName));
        template.Triggers.Add(CreateHoverTrigger(UIElement.IsKeyboardFocusWithinProperty, dictionary, BorderName));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }
}
