// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="Expander"/>, with the focus visual and the four styles of the toggle button of its
/// header (one for each expand direction) and the brushes of their states.
/// </summary>
internal static class ExpanderStyles
{
    /// <summary>The name of the toggle button that shows the header.</summary>
    internal const string HeaderSiteName = "HeaderSite";

    /// <summary>The name of the presenter of the content.</summary>
    internal const string ExpandSiteName = "ExpandSite";

    /// <summary>The name of the circle of the header button.</summary>
    internal const string CircleName = "circle";

    /// <summary>The name of the arrow of the header button.</summary>
    internal const string ArrowName = "arrow";

    /// <summary>The key of the focus visual of the header button (ExpanderFocusVisual in the theme sources).</summary>
    internal const string FocusVisualKey = "ı";

    /// <summary>The key of the style of the header button of an expander that opens down (ExpanderDownHeaderStyle in the theme sources).</summary>
    internal const string DownHeaderKey = "Ĳ";

    /// <summary>The key of the style of the header button of an expander that opens up (ExpanderUpHeaderStyle in the theme sources).</summary>
    internal const string UpHeaderKey = "ĳ";

    /// <summary>The key of the style of the header button of an expander that opens to the left (ExpanderLeftHeaderStyle in the theme sources).</summary>
    internal const string LeftHeaderKey = "Ĵ";

    /// <summary>The key of the style of the header button of an expander that opens to the right (ExpanderRightHeaderStyle in the theme sources).</summary>
    internal const string RightHeaderKey = "ĵ";

    /// <summary>The geometry of the arrow of a collapsed expander.</summary>
    internal const string CollapsedArrowData = "M 1,1.5 L 4.5,5 L 8,1.5";

    /// <summary>The geometry of the arrow of an expanded expander.</summary>
    internal const string ExpandedArrowData = "M 1,4.5  L 4.5,1  L 8,4.5";

    /// <summary>The side of the circle, and the width of the first column or the height of the first row of a header button.</summary>
    internal const double CircleSize = 19;

    /// <summary>The thickness of the circle of a pressed header button.</summary>
    internal const double PressedCircleThickness = 1.5;

    /// <summary>The margin of the content of a header button of an expander that opens down or up.</summary>
    private const string HorizontalContentMargin = "4,0,0,0";

    /// <summary>The margin of the content of a header button of an expander that opens to the left or right.</summary>
    private const string VerticalContentMargin = "0,4,0,0";

    /// <summary>The thickness of the arrow.</summary>
    private const double ArrowThickness = 2;

    /// <summary>The corner radius of the border of an expander.</summary>
    private const double CornerRadiusValue = 3;

    /// <summary>The rotation of the header button of an expander that opens up.</summary>
    private const double UpRotation = 180;

    /// <summary>The rotation of the header button of an expander that opens to the left.</summary>
    private const double LeftRotation = 90;

    /// <summary>The rotation of the header button of an expander that opens to the right.</summary>
    private const double RightRotation = -90;

    /// <summary>The dashes of the focus rectangle.</summary>
    private const string FocusDashes = "1 2";

    /// <summary>Gets the stroke of the circle (Expander.Static.Circle.Stroke).</summary>
    internal static SolidColorBrush CircleStroke { get; } = ThemeParts.CreateBrush("#FF333333");

    /// <summary>Gets the fill of the circle (Expander.Static.Circle.Fill).</summary>
    internal static SolidColorBrush CircleFill { get; } = ThemeParts.CreateBrush("#FFFFFFFF");

    /// <summary>Gets the stroke of the arrow (Expander.Static.Arrow.Stroke).</summary>
    internal static SolidColorBrush ArrowStroke { get; } = ThemeParts.CreateBrush("#FF333333");

    /// <summary>Gets the stroke of the circle under the mouse (Expander.MouseOver.Circle.Stroke).</summary>
    internal static SolidColorBrush MouseOverCircleStroke { get; } = ThemeParts.CreateBrush("#FF5593FF");

    /// <summary>Gets the fill of the circle under the mouse (Expander.MouseOver.Circle.Fill).</summary>
    internal static SolidColorBrush MouseOverCircleFill { get; } = ThemeParts.CreateBrush("#FFF3F9FF");

    /// <summary>Gets the stroke of the arrow under the mouse (Expander.MouseOver.Arrow.Stroke).</summary>
    internal static SolidColorBrush MouseOverArrowStroke { get; } = ThemeParts.CreateBrush("#FF000000");

    /// <summary>Gets the stroke of the circle of a pressed header button (Expander.Pressed.Circle.Stroke).</summary>
    internal static SolidColorBrush PressedCircleStroke { get; } = ThemeParts.CreateBrush("#FF3C77DD");

    /// <summary>Gets the fill of the circle of a pressed header button (Expander.Pressed.Circle.Fill).</summary>
    internal static SolidColorBrush PressedCircleFill { get; } = ThemeParts.CreateBrush("#FFD9ECFF");

    /// <summary>Gets the stroke of the arrow of a pressed header button (Expander.Pressed.Arrow.Stroke).</summary>
    internal static SolidColorBrush PressedArrowStroke { get; } = ThemeParts.CreateBrush("#FF000000");

    /// <summary>Gets the stroke of the circle of a disabled header button (Expander.Disabled.Circle.Stroke).</summary>
    internal static SolidColorBrush DisabledCircleStroke { get; } = ThemeParts.CreateBrush("#FFBCBCBC");

    /// <summary>Gets the fill of the circle of a disabled header button (Expander.Disabled.Circle.Fill).</summary>
    internal static SolidColorBrush DisabledCircleFill { get; } = ThemeParts.CreateBrush("#FFE6E6E6");

    /// <summary>Gets the stroke of the arrow of a disabled header button (Expander.Disabled.Arrow.Stroke).</summary>
    internal static SolidColorBrush DisabledArrowStroke { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("ĥ", CircleStroke);
        dictionary.Add("Ħ", CircleFill);
        dictionary.Add("ħ", ArrowStroke);
        dictionary.Add("Ĩ", MouseOverCircleStroke);
        dictionary.Add("ĩ", MouseOverCircleFill);
        dictionary.Add("Ī", MouseOverArrowStroke);
        dictionary.Add("ī", PressedCircleStroke);
        dictionary.Add("Ĭ", PressedCircleFill);
        dictionary.Add("ĭ", PressedArrowStroke);
        dictionary.Add("Į", DisabledCircleStroke);
        dictionary.Add("į", DisabledCircleFill);
        dictionary.Add("İ", DisabledArrowStroke);
        var focusVisual = CreateFocusVisual();
        var down = CreateHeaderStyle(null, false);
        var up = CreateHeaderStyle(UpRotation, false);
        var left = CreateHeaderStyle(LeftRotation, true);
        var right = CreateHeaderStyle(RightRotation, true);
        dictionary.Add(FocusVisualKey, focusVisual);
        dictionary.Add(DownHeaderKey, down);
        dictionary.Add(UpHeaderKey, up);
        dictionary.Add(LeftHeaderKey, left);
        dictionary.Add(RightHeaderKey, right);
        dictionary.Add(typeof(Expander), CreateStyle(focusVisual, down, up, left, right));
    }

    /// <summary>Creates the focus visual of the header button: a dotted rectangle in a border.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFocusVisual()
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        rectangle.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        rectangle.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle.SetValue(Shape.StrokeProperty, Brushes.Black);
        var dashes = DoubleCollection.Parse(FocusDashes);
        dashes.Freeze();
        rectangle.SetValue(Shape.StrokeDashArrayProperty, dashes);
        rectangle.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border = new FrameworkElementFactory(typeof(Border));
        border.AppendChild(rectangle);
        var template = new ControlTemplate { VisualTree = border };
        template.Seal();
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the header button for an expand direction: a circle with an arrow and the header beside or below it.</summary>
    /// <param name="rotation">The angle the circle and the arrow are turned by, or null when they are not turned.</param>
    /// <param name="vertical">Whether the circle is above the content rather than before it.</param>
    /// <returns>The style.</returns>
    private static Style CreateHeaderStyle(double? rotation, bool vertical)
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        AddHeaderDefinitions(grid, vertical);
        AddHeaderParts(grid, rotation);
        grid.AppendChild(CreateHeaderContent(vertical));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.AppendChild(grid);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border };
        AddHeaderTriggers(template.Triggers);
        template.Seal();
        var style = new Style(typeof(ToggleButton));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Adds the two columns or rows of the header button: the room of the circle and the rest.</summary>
    /// <param name="grid">The factory of the grid.</param>
    /// <param name="vertical">Whether the definitions are rows.</param>
    private static void AddHeaderDefinitions(FrameworkElementFactory grid, bool vertical)
    {
        var first = new FrameworkElementFactory(vertical ? typeof(RowDefinition) : typeof(ColumnDefinition));
        first.SetValue(vertical ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, new GridLength(CircleSize));
        var second = new FrameworkElementFactory(vertical ? typeof(RowDefinition) : typeof(ColumnDefinition));
        second.SetValue(vertical ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        grid.AppendChild(first);
        grid.AppendChild(second);
    }

    /// <summary>Adds the circle and the arrow, directly or in a grid that is turned.</summary>
    /// <param name="grid">The factory of the grid of the button.</param>
    /// <param name="rotation">The angle the circle and the arrow are turned by, or null when they are not turned.</param>
    private static void AddHeaderParts(FrameworkElementFactory grid, double? rotation)
    {
        var circle = new FrameworkElementFactory(typeof(Ellipse), CircleName);
        circle.SetValue(FrameworkElement.WidthProperty, CircleSize);
        circle.SetValue(FrameworkElement.HeightProperty, CircleSize);
        circle.SetValue(Shape.StrokeProperty, CircleStroke);
        circle.SetValue(Shape.FillProperty, CircleFill);
        circle.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        circle.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(Shape.StrokeProperty, ArrowStroke);
        arrow.SetValue(Shape.StrokeThicknessProperty, ArrowThickness);
        arrow.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(CollapsedArrowData));
        if (rotation is not { } angle)
        {
            grid.AppendChild(circle);
            grid.AppendChild(arrow);
            return;
        }

        var turned = new FrameworkElementFactory(typeof(Grid));
        var group = new TransformGroup();
        group.Children.Add(new RotateTransform(angle));
        group.Freeze();
        turned.SetValue(FrameworkElement.LayoutTransformProperty, group);
        turned.AppendChild(circle);
        turned.AppendChild(arrow);
        grid.AppendChild(turned);
    }

    /// <summary>Creates the presenter of the header of the header button: after the circle, or below it.</summary>
    /// <param name="vertical">Whether the presenter is in the second row rather than the second column.</param>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateHeaderContent(bool vertical)
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(vertical ? Grid.RowProperty : Grid.ColumnProperty, 1);
        presenter.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(vertical ? VerticalContentMargin : HorizontalContentMargin));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, vertical ? VerticalAlignment.Top : VerticalAlignment.Center);
        presenter.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        return presenter;
    }

    /// <summary>Adds the triggers of the header button: the arrow of the expanded state and the brushes of the states.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHeaderTriggers(TriggerCollection triggers)
    {
        triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            true,
            new Setter(ShapePath.DataProperty, ThemeParts.CreateGeometry(ExpandedArrowData), ArrowName)));
        triggers.Add(CreateStateTrigger(UIElement.IsMouseOverProperty, true, MouseOverCircleStroke, MouseOverCircleFill, MouseOverArrowStroke, null));
        triggers.Add(CreateStateTrigger(ButtonBase.IsPressedProperty, true, PressedCircleStroke, PressedCircleFill, PressedArrowStroke, PressedCircleThickness));
        triggers.Add(CreateStateTrigger(UIElement.IsEnabledProperty, false, DisabledCircleStroke, DisabledCircleFill, DisabledArrowStroke, null));
    }

    /// <summary>Creates the trigger that gives the circle and the arrow the brushes of a state.</summary>
    /// <param name="property">The state property.</param>
    /// <param name="value">The value of the state.</param>
    /// <param name="circleStroke">The stroke of the circle.</param>
    /// <param name="circleFill">The fill of the circle.</param>
    /// <param name="arrowStroke">The stroke of the arrow.</param>
    /// <param name="circleThickness">The stroke thickness of the circle, or null to keep it.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStateTrigger(
        DependencyProperty property,
        bool value,
        Brush circleStroke,
        Brush circleFill,
        Brush arrowStroke,
        double? circleThickness)
    {
        var trigger = ThemeParts.CreateTrigger(property, value, new Setter(Shape.StrokeProperty, circleStroke, CircleName));
        if (circleThickness is { } thickness)
        {
            trigger.Setters.Add(new Setter(Shape.StrokeThicknessProperty, thickness, CircleName));
        }

        trigger.Setters.Add(new Setter(Shape.FillProperty, circleFill, CircleName));
        trigger.Setters.Add(new Setter(Shape.StrokeProperty, arrowStroke, ArrowName));
        return trigger;
    }

    /// <summary>Creates the style of the expander.</summary>
    /// <param name="focusVisual">The focus visual of the header button.</param>
    /// <param name="down">The style of the header button of an expander that opens down.</param>
    /// <param name="up">The style of the header button of an expander that opens up.</param>
    /// <param name="left">The style of the header button of an expander that opens to the left.</param>
    /// <param name="right">The style of the header button of an expander that opens to the right.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Style focusVisual, Style down, Style up, Style left, Style right)
    {
        var style = new Style(typeof(Expander));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        var template = new ControlTemplate(typeof(Expander)) { VisualTree = CreateTemplateRoot(focusVisual, down) };
        AddTriggers(template.Triggers, up, left, right);
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the root of the template: a border around a dock panel with the header button and the content.</summary>
    /// <param name="focusVisual">The focus visual of the header button.</param>
    /// <param name="down">The style of the header button of an expander that opens down.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateTemplateRoot(Style focusVisual, Style down)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(CornerRadiusValue));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var panel = new FrameworkElementFactory(typeof(DockPanel));
        panel.AppendChild(CreateHeaderSite(focusVisual, down));
        var expandSite = new FrameworkElementFactory(typeof(ContentPresenter), ExpandSiteName);
        expandSite.SetValue(DockPanel.DockProperty, Dock.Bottom);
        expandSite.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        expandSite.SetValue(UIElement.FocusableProperty, false);
        ThemeParts.TemplateBind(expandSite, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(expandSite, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(expandSite, FrameworkElement.MarginProperty, Control.PaddingProperty);
        panel.AppendChild(expandSite);
        border.AppendChild(panel);
        return border;
    }

    /// <summary>Creates the toggle button that shows the header and toggles the expanded state.</summary>
    /// <param name="focusVisual">The focus visual of the header button.</param>
    /// <param name="down">The style of the header button of an expander that opens down.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateHeaderSite(Style focusVisual, Style down)
    {
        var button = new FrameworkElementFactory(typeof(ToggleButton), HeaderSiteName);
        button.SetValue(DockPanel.DockProperty, Dock.Top);
        button.SetValue(FrameworkElement.MarginProperty, new Thickness(1));
        button.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        button.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        button.SetValue(FrameworkElement.StyleProperty, down);
        button.SetValue(FrameworkElement.FocusVisualStyleProperty, focusVisual);
        button.SetValue(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(Expander.IsExpandedProperty), Mode = BindingMode.TwoWay });
        ThemeParts.TemplateBind(button, ContentControl.ContentProperty, HeaderedContentControl.HeaderProperty);
        ThemeParts.TemplateBind(button, ContentControl.ContentTemplateProperty, HeaderedContentControl.HeaderTemplateProperty);
        ThemeParts.TemplateBind(button, ContentControl.ContentTemplateSelectorProperty, HeaderedContentControl.HeaderTemplateSelectorProperty);
        ThemeParts.TemplateBind(button, Control.ForegroundProperty, Control.ForegroundProperty);
        ThemeParts.TemplateBind(button, Control.PaddingProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(button, Control.FontFamilyProperty, Control.FontFamilyProperty);
        ThemeParts.TemplateBind(button, Control.FontSizeProperty, Control.FontSizeProperty);
        ThemeParts.TemplateBind(button, Control.FontStyleProperty, Control.FontStyleProperty);
        ThemeParts.TemplateBind(button, Control.FontStretchProperty, Control.FontStretchProperty);
        ThemeParts.TemplateBind(button, Control.FontWeightProperty, Control.FontWeightProperty);
        ThemeParts.TemplateBind(button, Control.HorizontalContentAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(button, Control.VerticalContentAlignmentProperty, Control.VerticalContentAlignmentProperty);
        return button;
    }

    /// <summary>Adds the triggers of the expander: the visible content and the placement of the header and the content for each direction.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="up">The style of the header button of an expander that opens up.</param>
    /// <param name="left">The style of the header button of an expander that opens to the left.</param>
    /// <param name="right">The style of the header button of an expander that opens to the right.</param>
    private static void AddTriggers(TriggerCollection triggers, Style up, Style left, Style right)
    {
        triggers.Add(ThemeParts.CreateTrigger(Expander.IsExpandedProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Visible, ExpandSiteName)));
        triggers.Add(CreateDirectionTrigger(ExpandDirection.Right, Dock.Right, Dock.Left, right));
        triggers.Add(CreateDirectionTrigger(ExpandDirection.Up, Dock.Top, Dock.Bottom, up));
        triggers.Add(CreateDirectionTrigger(ExpandDirection.Left, Dock.Left, Dock.Right, left));
        triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
    }

    /// <summary>Creates the trigger that places the content and the header button for an expand direction and gives the button its style.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="contentDock">The side of the content.</param>
    /// <param name="headerDock">The side of the header button.</param>
    /// <param name="headerStyle">The style of the header button.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateDirectionTrigger(ExpandDirection direction, Dock contentDock, Dock headerDock, Style headerStyle) =>
        ThemeParts.CreateTrigger(
            Expander.ExpandDirectionProperty,
            direction,
            new Setter(DockPanel.DockProperty, contentDock, ExpandSiteName),
            new Setter(DockPanel.DockProperty, headerDock, HeaderSiteName),
            new Setter(FrameworkElement.StyleProperty, headerStyle, HeaderSiteName));
}
