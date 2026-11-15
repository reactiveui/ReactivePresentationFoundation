// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the styles of the parts of the template: the toggle button that opens the drop down and the text box of an editable combo box.</content>
public partial class RibbonComboBox
{
    /// <summary>The name of the border around the arrow of the toggle button.</summary>
    private const string ToggleOuterBorderName = "OuterBorder";

    /// <summary>The name of the border around the arrow, inside the outer border.</summary>
    private const string ToggleInnerBorderName = "InnerBorder";

    /// <summary>The name of the arrow.</summary>
    private const string ToggleArrowName = "Arrow";

    /// <summary>The name of the group in which the width of the column of the toggle button is shared.</summary>
    private const string ToggleButtonGroup = "ToggleButtonGroup";

    /// <summary>The data of the geometry of the arrow of the toggle button.</summary>
    private const string ToggleArrowData = "M 0 0 L 2.5 3 L 5 0 Z";

    /// <summary>The width of the toggle button.</summary>
    private const double ToggleWidth = 14;

    /// <summary>The geometry of the arrow of the toggle button.</summary>
    private static readonly Geometry ToggleArrowGeometry = CreateGeometry(ToggleArrowData);

    /// <summary>The brush the inner border of the toggle button has while the mouse is over it or it has the focus.</summary>
    private static readonly Brush ToggleInnerHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>
    /// Creates the style of the toggle button of the template: it draws the arrow that opens the drop down, and takes its brushes from the ribbon.
    /// The toggle button of a combo box that is not editable covers the whole box, with the arrow in the last column.
    /// </summary>
    /// <param name="editable">True for the toggle button of an editable combo box.</param>
    /// <returns>The style.</returns>
    private static Style CreateToggleButtonStyle(bool editable)
    {
        var style = new Style(typeof(RibbonToggleButton));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonToggleButton.FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        var template = new ControlTemplate(typeof(RibbonToggleButton)) { Factory = owner => CreateToggleTemplateTree(owner, editable) };
        AddToggleStateTriggers(template.Triggers, editable);
        AddToggleHighContrastTriggers(template.Triggers, editable);
        style.Setters.Add(new Setter(TemplateProperty, template));
        return style;
    }

    /// <summary>Adds the triggers that show the mouse, the focus, the checked state and the pressed state of the toggle button.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="editable">True for the toggle button of an editable combo box, which does not show the focus.</param>
    private static void AddToggleStateTriggers(TriggerCollection triggers, bool editable)
    {
        triggers.Add(CreateToggleStateTrigger(IsMouseOverProperty, RibbonToggleButton.MouseOverBackgroundProperty, RibbonToggleButton.MouseOverBorderBrushProperty, ToggleInnerHighlight));
        if (!editable)
        {
            triggers.Add(CreateToggleStateTrigger(IsKeyboardFocusedProperty, RibbonToggleButton.FocusedBackgroundProperty, RibbonToggleButton.FocusedBorderBrushProperty, ToggleInnerHighlight));
        }

        triggers.Add(CreateToggleStateTrigger(
            ToggleButton.IsCheckedProperty,
            RibbonToggleButton.CheckedBackgroundProperty,
            RibbonToggleButton.CheckedBorderBrushProperty,
            TemplateTree.CheckedInnerHighlight));
        triggers.Add(CreateToggleStateTrigger(
            ButtonBase.IsPressedProperty,
            RibbonToggleButton.PressedBackgroundProperty,
            RibbonToggleButton.PressedBorderBrushProperty,
            Brushes.Transparent));
    }

    /// <summary>Creates the trigger that gives the borders of the toggle button the brushes of a state while the state is on.</summary>
    /// <param name="state">The property of the state.</param>
    /// <param name="background">The property that has the background of the state.</param>
    /// <param name="borderBrush">The property that has the border brush of the state.</param>
    /// <param name="innerBorderBrush">The brush of the inner border.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateToggleStateTrigger(DependencyProperty state, DependencyProperty background, DependencyProperty borderBrush, Brush innerBorderBrush) =>
        TemplateTree.CreateTrigger(
            state,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(background), ToggleOuterBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(borderBrush), ToggleOuterBorderName),
            new Setter(Border.BorderBrushProperty, innerBorderBrush, ToggleInnerBorderName));

    /// <summary>Adds the triggers that replace the brushes of the toggle button with the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="editable">True for the toggle button of an editable combo box, which does not show the focus.</param>
    private static void AddToggleHighContrastTriggers(TriggerCollection triggers, bool editable)
    {
        triggers.Add(CreateToggleHighContrastTrigger(ToggleButton.IsCheckedProperty, SystemColors.ControlBrushKey, true));
        triggers.Add(CreateToggleHighContrastTrigger(ButtonBase.IsPressedProperty, SystemColors.ControlBrushKey, false));
        triggers.Add(CreateToggleHighContrastTrigger(IsMouseOverProperty, SystemColors.ControlLightBrushKey, true));
        if (!editable)
        {
            triggers.Add(CreateToggleHighContrastTrigger(IsKeyboardFocusedProperty, SystemColors.ControlLightBrushKey, true));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [
                (TemplateTree.SelfBinding(IsMouseOverProperty), true),
                (TemplateTree.SelfBinding(ToggleButton.IsCheckedProperty), true),
                (SystemParametersProxy.CreateHighContrastBinding(), true),
            ],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ToggleOuterBorderName)));
    }

    /// <summary>Creates the trigger for a state of the toggle button under high contrast: the highlight colors.</summary>
    /// <param name="state">The property of the state.</param>
    /// <param name="borderKey">The key of the system brush of the border.</param>
    /// <param name="clearsInnerBorder">Whether the trigger also makes the inner border transparent.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateToggleHighContrastTrigger(DependencyProperty state, ResourceKey borderKey, bool clearsInnerBorder)
    {
        var setters = new List<Setter>
        {
            new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ToggleOuterBorderName),
            new(Border.BorderBrushProperty, new DynamicResourceExtension(borderKey), ToggleOuterBorderName),
            new(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ToggleArrowName),
        };
        if (clearsInnerBorder)
        {
            setters.Add(new(Border.BorderBrushProperty, Brushes.Transparent, ToggleInnerBorderName));
        }

        return TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(state), true), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            [.. setters]);
    }

    /// <summary>Builds the tree of the template of the toggle button: the arrow in two borders.</summary>
    /// <param name="owner">The toggle button.</param>
    /// <param name="editable">True for the toggle button of an editable combo box, which is only the arrow.</param>
    /// <returns>The root of the tree.</returns>
    private static FrameworkElement CreateToggleTemplateTree(Control owner, bool editable)
    {
        var outer = new Border { Width = ToggleWidth, SnapsToDevicePixels = true };
        var inner = new Border { BorderThickness = new(1), SnapsToDevicePixels = true, Background = Brushes.Transparent };
        var arrow = new System.Windows.Shapes.Path { Data = ToggleArrowGeometry, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        FrameworkElement root = outer;
        if (!editable)
        {
            // The column of the arrow is as wide as the column the combo box reserves for it.
            var grid = new Grid { Background = Brushes.Transparent };
            grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, SharedSizeGroup = ToggleButtonGroup });
            Grid.SetColumn(outer, 1);
            _ = grid.Children.Add(outer);
            root = grid;
        }

        var names = TemplateTree.CreateNames(root);
        _ = TemplateTree.Named(names, ToggleOuterBorderName, outer);
        _ = TemplateTree.Named(names, ToggleInnerBorderName, inner);
        _ = TemplateTree.Named(names, ToggleArrowName, arrow);
        TemplateTree.Bind(outer, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outer, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outer, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        inner.SetTemplateValue(Border.BorderBrushProperty, Brushes.Transparent);
        TemplateTree.Bind(arrow, Shape.FillProperty, owner, ForegroundProperty);
        inner.Child = arrow;
        outer.Child = inner;
        return root;
    }

    /// <summary>
    /// Creates the style of the text box of an editable combo box: it hosts its text in a scroll viewer without scroll bars, and takes the properties
    /// of the accessibility from the combo box.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreateEditableTextBoxStyle()
    {
        var style = new Style(typeof(TextBox));

        // WPF sets these only when the application is not set to the compatibility with the accessibility of the .NET Framework 4.7.2, which RPF does not have.
        style.Setters.Add(new Setter(AutomationProperties.NameProperty, CreateComboBoxBinding(AutomationProperties.NameProperty)));
        style.Setters.Add(new Setter(AutomationProperties.LabeledByProperty, CreateComboBoxBinding(AutomationProperties.LabeledByProperty)));
        style.Setters.Add(new Setter(AutomationProperties.HelpTextProperty, CreateComboBoxBinding(AutomationProperties.HelpTextProperty)));
        style.Setters.Add(new Setter(OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(AllowDropProperty, true));
        style.Setters.Add(new Setter(MinWidthProperty, 0.0));
        style.Setters.Add(new Setter(MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(TemplateProperty, new ControlTemplate(typeof(TextBox)) { Factory = static _ => CreateTextBoxTemplateTree() }));
        return style;
    }

    /// <summary>Creates a one-way binding to a property of the nearest combo box above the element the binding is evaluated for.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateComboBoxBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonComboBox), 1), Path = new(property), Mode = BindingMode.OneWay };

    /// <summary>Builds the tree of the template of the text box: the scroll viewer that hosts the text.</summary>
    /// <returns>The root of the tree.</returns>
    private static ScrollViewer CreateTextBoxTemplateTree()
    {
        var scrollViewer = new ScrollViewer
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Background = Brushes.Transparent,
        };
        var names = TemplateTree.CreateNames(scrollViewer);
        _ = TemplateTree.Named(names, ContentHostName, scrollViewer);
        return scrollViewer;
    }
}
