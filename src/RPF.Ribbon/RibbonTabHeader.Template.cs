// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the tab header, which WPF reads from its theme dictionary.</content>
public partial class RibbonTabHeader
{
    /// <summary>The name of the grid that is the root of the template.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border inside the outer border.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The minimum height of the header.</summary>
    private const double HeaderMinHeight = 22;

    /// <summary>The radius of the upper corners of the borders.</summary>
    private const double CornerSize = 3;

    /// <summary>The tab index of a header whose tab is selected, which takes it out of the tab order.</summary>
    private const int SelectedTabIndex = -1;

    /// <summary>The color of the text of a disabled header.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromRgb(0x9E, 0x9E, 0x9E));

    /// <summary>The light border that is drawn inside the colored border.</summary>
    private static readonly Brush InnerHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x88, 0xFF, 0xFF, 0xFF));

    /// <summary>The background of the header while its tab is selected.</summary>
    private static readonly LinearGradientBrush DefaultCheckedBackground = CreateCheckedBackground();

    /// <summary>The margin of the header.</summary>
    private static readonly Thickness HeaderMargin = new(0, 1, 0, 0);

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness HeaderPadding = new(9, 1, 9, 0);

    /// <summary>The thickness of the borders.</summary>
    private static readonly Thickness BorderSize = new(1, 1, 1, 0);

    /// <summary>The margin of the outer border.</summary>
    private static readonly Thickness OuterBorderMargin = new(2, -1, 2.5, 0);

    /// <summary>The radius of the corners of the borders.</summary>
    private static readonly CornerRadius UpperCorners = new(CornerSize, CornerSize, 0, 0);

    /// <summary>Creates the default style: a header that takes its colors from the ribbon, with the template and the triggers of its states.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonTabHeader));
        style.Setters.Add(new Setter(MarginProperty, HeaderMargin));
        style.Setters.Add(new Setter(PaddingProperty, HeaderPadding));
        style.Setters.Add(new Setter(MinHeightProperty, HeaderMinHeight));
        style.Setters.Add(new Setter(BackgroundProperty, TemplateTree.RibbonValue(BackgroundProperty)));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, DefaultCheckedBackground));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Triggers.Add(TemplateTree.CreateTrigger(IsRibbonTabSelectedProperty, true, new Setter(TabIndexProperty, SelectedTabIndex)));
        return style;
    }

    /// <summary>Creates the background of a selected header: white fading to transparent.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateCheckedBackground()
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the default template.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonTabHeader)) { Factory = CreateTemplateTree };
        var triggers = template.Triggers;
        triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));

        // This comes first, so it does not override the more specific high contrast triggers.
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderTemplatePartName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, OuterBorderTemplatePartName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, OuterBorderTemplatePartName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName)));
        AddSelectedBorderTriggers(triggers);
        AddMouseOverAndFocusedBorderTriggers(triggers);
        AddContextualBorderTriggers(triggers);
        AddBackgroundTriggers(triggers);
        AddForegroundTriggers(triggers);
        return template;
    }

    /// <summary>Adds the triggers that draw the border of the selected tab, in high contrast and not.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddSelectedBorderTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateBareBorderTrigger(
            CheckedBorderBrushValue,
            [HighContrast(false),
            State(IsRibbonTabSelectedProperty, true),
            RibbonState(Ribbon.IsMinimizedProperty, false),
            GridMouseOver(false),
            State(IsKeyboardFocusedProperty, false),
            State(IsContextualTabProperty, false)]));
        triggers.Add(CreateBareBorderTrigger(
            CheckedBorderBrushValue,
            [HighContrast(false), State(IsRibbonTabSelectedProperty, true), RibbonState(Ribbon.IsDropDownOpenProperty, true), State(IsContextualTabProperty, false)]));
        triggers.Add(CreateBareBorderTrigger(
            HighlightTextValue,
            [HighContrast(true), State(IsRibbonTabSelectedProperty, true), RibbonState(Ribbon.IsDropDownOpenProperty, true)]));
        triggers.Add(CreateBareBorderTrigger(
            HighlightTextValue,
            [HighContrast(true), State(IsRibbonTabSelectedProperty, true), RibbonState(Ribbon.IsMinimizedProperty, false), GridMouseOver(false), State(IsKeyboardFocusedProperty, false)]));
    }

    /// <summary>Adds the triggers that draw the border of a header the mouse is over, or that has the focus.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddMouseOverAndFocusedBorderTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateBorderTrigger(
            MouseOverBorderValue,
            [HighContrast(false), State(IsRibbonTabSelectedProperty, true), RibbonState(Ribbon.IsMinimizedProperty, false), GridMouseOver(true), State(IsContextualTabProperty, true)]));
        triggers.Add(CreateBorderTrigger(
            MouseOverBorderValue,
            [HighContrast(false), RibbonState(Ribbon.IsMinimizedProperty, false), GridMouseOver(true), State(IsContextualTabProperty, false)]));
        triggers.Add(CreateBorderTrigger(
            MouseOverBorderValue,
            [HighContrast(false),
            RibbonState(Ribbon.IsMinimizedProperty, true),
            RibbonState(Ribbon.IsDropDownOpenProperty, false),
            GridMouseOver(true),
            State(IsContextualTabProperty, false)]));
        triggers.Add(CreateBorderTrigger(
            FocusedBorderValue,
            [HighContrast(false),
            State(IsRibbonTabSelectedProperty, true),
            RibbonState(Ribbon.IsMinimizedProperty, false),
            State(IsKeyboardFocusedProperty, true),
            State(IsContextualTabProperty, true)]));
        triggers.Add(CreateBorderTrigger(
            FocusedBorderValue,
            [HighContrast(false), RibbonState(Ribbon.IsMinimizedProperty, false), State(IsKeyboardFocusedProperty, true), State(IsContextualTabProperty, false)]));
        triggers.Add(CreateBorderTrigger(
            FocusedBorderValue,
            [HighContrast(false),
            RibbonState(Ribbon.IsMinimizedProperty, true),
            RibbonState(Ribbon.IsDropDownOpenProperty, false),
            State(IsKeyboardFocusedProperty, true),
            State(IsContextualTabProperty, false)]));
    }

    /// <summary>Adds the triggers that draw the border of the header of a contextual tab in the color of its group.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddContextualBorderTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateBorderTrigger(
            ContextualBorderValue,
            [HighContrast(false),
            State(IsContextualTabProperty, true),
            RibbonState(Ribbon.IsMinimizedProperty, true),
            RibbonState(Ribbon.IsDropDownOpenProperty, false),
            GridMouseOver(true)]));
        triggers.Add(CreateBorderTrigger(
            ContextualBorderValue,
            [HighContrast(false),
            State(IsContextualTabProperty, true),
            RibbonState(Ribbon.IsMinimizedProperty, true),
            RibbonState(Ribbon.IsDropDownOpenProperty, false),
            State(IsKeyboardFocusedProperty, true)]));
        triggers.Add(CreateBorderTrigger(
            ContextualBorderValue,
            [HighContrast(false), State(IsContextualTabProperty, true), RibbonState(Ribbon.IsDropDownOpenProperty, true), State(IsRibbonTabSelectedProperty, true)]));
        triggers.Add(CreateBorderTrigger(
            ContextualBorderValue,
            [HighContrast(false), State(IsContextualTabProperty, true), State(IsRibbonTabSelectedProperty, false), RibbonState(Ribbon.IsMinimizedProperty, false), GridMouseOver(true)]));
        triggers.Add(CreateBorderTrigger(
            ContextualBorderValue,
            [HighContrast(false),
            State(IsContextualTabProperty, true),
            State(IsRibbonTabSelectedProperty, true),
            RibbonState(Ribbon.IsMinimizedProperty, false),
            GridMouseOver(false),
            State(IsKeyboardFocusedProperty, false)]));
    }

    /// <summary>Adds the triggers that set the background of the outer border, and the background of the inner border.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddBackgroundTriggers(TriggerCollection triggers)
    {
        // High contrast highlights what the mouse is over, what has the focus and what is selected.
        triggers.Add(CreateOuterBackgroundTrigger(HighlightValue, [HighContrast(true), GridMouseOver(true)]));
        triggers.Add(CreateOuterBackgroundTrigger(HighlightValue, [HighContrast(true), State(IsKeyboardFocusedProperty, true)]));
        triggers.Add(CreateOuterBackgroundTrigger(HighlightValue, [HighContrast(true), RibbonState(Ribbon.IsDropDownOpenProperty, true), State(IsRibbonTabSelectedProperty, true)]));
        triggers.Add(CreateOuterBackgroundTrigger(HighlightValue, [HighContrast(true), RibbonState(Ribbon.IsMinimizedProperty, false), State(IsRibbonTabSelectedProperty, true)]));
        triggers.Add(CreateOuterBackgroundTrigger(
            CheckedBackgroundValue,
            [HighContrast(false), State(IsRibbonTabSelectedProperty, true)]));

        // While the drop down of a minimized ribbon is open, only the header of the selected tab is highlighted.
        triggers.Add(CreateOuterBackgroundTrigger(
            TransparentValue,
            [HighContrast(true), GridMouseOver(true), RibbonState(Ribbon.IsDropDownOpenProperty, true), State(IsRibbonTabSelectedProperty, false)]));
        triggers.Add(CreateOuterBackgroundTrigger(
            TransparentValue,
            [HighContrast(true), State(IsKeyboardFocusedProperty, true), RibbonState(Ribbon.IsDropDownOpenProperty, true), State(IsRibbonTabSelectedProperty, false)]));
        triggers.Add(CreateOuterBackgroundTrigger(
            BackgroundValue,
            [HighContrast(false), RibbonState(Ribbon.IsMinimizedProperty, true), RibbonState(Ribbon.IsDropDownOpenProperty, false), State(IsRibbonTabSelectedProperty, true)]));
    }

    /// <summary>Adds the triggers that set the foreground, and the background of the inner border.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddForegroundTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateForegroundTrigger([HighContrast(true), GridMouseOver(true)]));
        triggers.Add(CreateForegroundTrigger([HighContrast(true), State(IsKeyboardFocusedProperty, true)]));
        triggers.Add(CreateForegroundTrigger([HighContrast(true), State(IsRibbonTabSelectedProperty, true)]));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [HighContrast(false), GridMouseOver(true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [HighContrast(false), State(IsKeyboardFocusedProperty, true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(FocusedBackgroundProperty), InnerBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [State(IsEnabledProperty, false), HighContrast(true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName)));
    }

    /// <summary>Creates a condition on the high contrast setting.</summary>
    /// <param name="value">The value of the setting.</param>
    /// <returns>The binding with the value.</returns>
    private static (Binding Binding, object Value) HighContrast(bool value) => (SystemParametersProxy.CreateHighContrastBinding(), value);

    /// <summary>Creates a condition on a property of the header.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The binding with the value.</returns>
    private static (Binding Binding, object Value) State(DependencyProperty property, object value) => (TemplateTree.SelfBinding(property), value);

    /// <summary>Creates a condition on a property of the ribbon of the header.</summary>
    /// <param name="property">The property of the ribbon.</param>
    /// <param name="value">The value.</param>
    /// <returns>The binding with the value.</returns>
    private static (Binding Binding, object Value) RibbonState(DependencyProperty property, object value) => (TemplateTree.SelfBinding(RibbonProperty, property), value);

    /// <summary>Creates a condition on the mouse being over the root of the template.</summary>
    /// <param name="value">Whether the mouse is over it.</param>
    /// <returns>The binding with the value.</returns>
    private static (Binding Binding, object Value) GridMouseOver(bool value) => (TemplateTree.SelfBinding(IsMouseOverProperty), value);

    /// <summary>Creates the value of the border brush of a selected header.</summary>
    /// <returns>The binding.</returns>
    private static object CheckedBorderBrushValue() => TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty);

    /// <summary>Creates the value of the border brush of a header the mouse is over.</summary>
    /// <returns>The binding.</returns>
    private static object MouseOverBorderValue() => TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty);

    /// <summary>Creates the value of the border brush of a header that has the focus.</summary>
    /// <returns>The binding.</returns>
    private static object FocusedBorderValue() => TemplateTree.TemplatedParentBinding(FocusedBorderBrushProperty);

    /// <summary>Creates the value of the border brush of the header of a contextual tab: the color of its group.</summary>
    /// <returns>The binding.</returns>
    private static object ContextualBorderValue() => TemplateTree.TemplatedParentBinding(ContextualTabGroupProperty, BackgroundProperty);

    /// <summary>Creates the value of the border brush under high contrast.</summary>
    /// <returns>The resource reference.</returns>
    private static object HighlightTextValue() => new DynamicResourceExtension(SystemColors.HighlightTextBrushKey);

    /// <summary>Creates the value of the background under high contrast.</summary>
    /// <returns>The resource reference.</returns>
    private static object HighlightValue() => new DynamicResourceExtension(SystemColors.HighlightBrushKey);

    /// <summary>Creates the value of the background of a selected header.</summary>
    /// <returns>The binding.</returns>
    private static object CheckedBackgroundValue() => TemplateTree.TemplatedParentBinding(CheckedBackgroundProperty);

    /// <summary>Creates the value of the background of the header itself.</summary>
    /// <returns>The binding.</returns>
    private static object BackgroundValue() => TemplateTree.TemplatedParentBinding(BackgroundProperty);

    /// <summary>Creates the transparent background.</summary>
    /// <returns>The brush.</returns>
    private static object TransparentValue() => Brushes.Transparent;

    /// <summary>Creates a trigger that sets the border brush of the outer border to a value and draws the light border inside it.</summary>
    /// <param name="outerBrush">The factory of the border brush of the outer border.</param>
    /// <param name="conditions">The conditions.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateBorderTrigger(Func<object> outerBrush, (Binding Binding, object Value)[] conditions) =>
        TemplateTree.CreateMultiDataTrigger(
            conditions,
            new Setter(Border.BorderBrushProperty, outerBrush(), OuterBorderTemplatePartName),
            new Setter(Border.BorderBrushProperty, InnerHighlight, InnerBorderName));

    /// <summary>Creates a trigger that sets the border brush of the outer border to a value and removes the border brush of the inner border.</summary>
    /// <param name="outerBrush">The factory of the border brush of the outer border.</param>
    /// <param name="conditions">The conditions.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateBareBorderTrigger(Func<object> outerBrush, (Binding Binding, object Value)[] conditions) =>
        TemplateTree.CreateMultiDataTrigger(
            conditions,
            new Setter(Border.BorderBrushProperty, outerBrush(), OuterBorderTemplatePartName),
            new Setter(Border.BorderBrushProperty, null, InnerBorderName));

    /// <summary>Creates a trigger that sets the background of the outer border.</summary>
    /// <param name="value">The factory of the background.</param>
    /// <param name="conditions">The conditions.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateOuterBackgroundTrigger(Func<object> value, (Binding Binding, object Value)[] conditions) =>
        TemplateTree.CreateMultiDataTrigger(conditions, new Setter(Border.BackgroundProperty, value(), OuterBorderTemplatePartName));

    /// <summary>Creates a trigger that makes the text highlighted under high contrast.</summary>
    /// <param name="conditions">The conditions.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateForegroundTrigger((Binding Binding, object Value)[] conditions) =>
        TemplateTree.CreateMultiDataTrigger(conditions, new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName));

    /// <summary>Builds the tree of the default template: the content in two borders with rounded upper corners.</summary>
    /// <param name="owner">The header.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        var outerBorder = TemplateTree.Named(names, OuterBorderTemplatePartName, new Border { BorderThickness = BorderSize, Margin = OuterBorderMargin });
        outerBorder.SetTemplateValue(Border.CornerRadiusProperty, UpperCorners);
        TemplateTree.Bind(outerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        _ = mainGrid.Children.Add(outerBorder);
        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border { BorderThickness = BorderSize });
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, UpperCorners);
        RenderOptions.SetClearTypeHint(innerBorder, ClearTypeHint.Enabled);
        TemplateTree.Bind(innerBorder, Border.PaddingProperty, owner, PaddingProperty);
        outerBorder.Child = innerBorder;
        var presenter = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, ContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, ContentTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, ContentTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, ContentStringFormatProperty);
        innerBorder.Child = presenter;
        return mainGrid;
    }
}
