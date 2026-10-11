// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>Builds the values and the template parts the styles of the Aero2 theme dictionary share, from their XAML notation.</summary>
internal static class ThemeParts
{
    /// <summary>The name the content presenter of a button, check box or radio button template has.</summary>
    internal const string ContentPresenterName = "contentPresenter";

    /// <summary>The name the root grid of a check box or radio button template has.</summary>
    internal const string TemplateRootName = "templateRoot";

    /// <summary>The name the grid around the option mark of a check box or radio button has.</summary>
    internal const string MarkGridName = "markGrid";

    /// <summary>The name the option mark of a check box or radio button has.</summary>
    internal const string OptionMarkName = "optionMark";

    /// <summary>The column of the content presenter of a check box or radio button.</summary>
    private const int ContentColumn = 1;

    /// <summary>Converts the thicknesses the XAML writes as text.</summary>
    private static readonly ThicknessConverter Thicknesses = new();

    /// <summary>Gets the reference to the text color of the system, which the theme takes as a dynamic resource.</summary>
    internal static DynamicResourceExtension ControlTextBrush { get; } = new(SystemColors.ControlTextBrushKey);

    /// <summary>Creates a frozen brush from its XAML color notation.</summary>
    /// <param name="color">The color, such as #FFDDDDDD.</param>
    /// <returns>The brush.</returns>
    internal static SolidColorBrush CreateBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)!);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen vertical gradient brush from the color at the top to the color at the bottom.</summary>
    /// <param name="start">The color at the top.</param>
    /// <param name="end">The color at the bottom.</param>
    /// <returns>The brush.</returns>
    internal static LinearGradientBrush CreateGradient(string start, string end)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(start)!, 0));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(end)!, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen linear gradient brush from the notation of its start and end points and of its stops.</summary>
    /// <param name="start">The start point, such as 0.5,0.</param>
    /// <param name="end">The end point, such as 0.5,1.</param>
    /// <param name="stops">The stops as pairs of a color and an offset, separated by semicolons: #FFE4EAF0 0; #FFECF0F4 0.16.</param>
    /// <param name="freeze">Whether to freeze the brush, which a storyboard cannot animate.</param>
    /// <returns>The brush.</returns>
    internal static LinearGradientBrush CreateStopsGradient(string start, string end, string stops, bool freeze = true)
    {
        var brush = new LinearGradientBrush { StartPoint = Point.Parse(start), EndPoint = Point.Parse(end) };
        foreach (var stop in stops.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = stop.Split(' ');
            brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(parts[0])!, parts.Length > 1 ? double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) : 0));
        }

        if (freeze)
        {
            brush.Freeze();
        }

        return brush;
    }

    /// <summary>Converts a thickness from its XAML notation.</summary>
    /// <param name="thickness">The thickness, such as 4,-1,0,0.</param>
    /// <returns>The thickness.</returns>
    internal static Thickness ParseThickness(string thickness) => (Thickness)Thicknesses.ConvertFromInvariantString(thickness)!;

    /// <summary>Creates a frozen geometry from its path markup.</summary>
    /// <param name="data">The path markup.</param>
    /// <returns>The geometry.</returns>
    internal static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Gives a property of a template part the value of a property of the templated control, as a TemplateBinding does.</summary>
    /// <param name="part">The template part.</param>
    /// <param name="property">The property of the part.</param>
    /// <param name="source">The property of the templated control.</param>
    internal static void TemplateBind(FrameworkElementFactory part, DependencyProperty property, DependencyProperty source) =>
        part.SetValue(property, new TemplateBindingExtension(source));

    /// <summary>Creates a binding to a property of the templated parent, as {Binding Path, RelativeSource={RelativeSource TemplatedParent}} does.</summary>
    /// <param name="property">The property of the templated parent.</param>
    /// <param name="mode">The mode of the binding.</param>
    /// <returns>The binding.</returns>
    internal static Binding CreateTemplatedParentBinding(DependencyProperty property, BindingMode mode = BindingMode.Default) =>
        new() { RelativeSource = RelativeSource.TemplatedParent, Path = new(property), Mode = mode };

    /// <summary>Creates a binding to a property of the element a trigger is evaluated for, as {Binding Path, RelativeSource={RelativeSource Self}} does.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    internal static Binding CreateSelfBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(property) };

    /// <summary>Creates a property trigger with its setters.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value that activates the trigger.</param>
    /// <param name="setters">The setters.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateTrigger(DependencyProperty property, object? value, params Setter[] setters)
    {
        var trigger = new Trigger { Property = property, Value = value };
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates a multi trigger with its setters.</summary>
    /// <param name="conditions">The conditions that must all hold.</param>
    /// <param name="setters">The setters.</param>
    /// <returns>The trigger.</returns>
    internal static MultiTrigger CreateMultiTrigger(Condition[] conditions, params Setter[] setters)
    {
        var trigger = new MultiTrigger();
        foreach (var condition in conditions)
        {
            trigger.Conditions.Add(condition);
        }

        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates a binding to a property of the nearest ancestor of a type, as {Binding Path, RelativeSource={RelativeSource AncestorType=...}} does.</summary>
    /// <param name="ancestorType">The type of the ancestor.</param>
    /// <param name="property">The property of the ancestor.</param>
    /// <returns>The binding.</returns>
    internal static Binding CreateAncestorBinding(Type ancestorType, DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = ancestorType }, Path = new(property) };

    /// <summary>
    /// Creates the content presenter of a button, check box or radio button template: it recognizes access keys, takes the padding as its
    /// margin and the content alignments as its alignments, and cannot take the focus.
    /// </summary>
    /// <param name="column">Whether the presenter is in the second column of the grid of the template.</param>
    /// <returns>The factory of the presenter.</returns>
    internal static FrameworkElementFactory CreateContentPresenter(bool column)
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentPresenterName);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        if (column)
        {
            presenter.SetValue(Grid.ColumnProperty, ContentColumn);
        }

        TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        presenter.SetValue(UIElement.FocusableProperty, false);
        return presenter;
    }

    /// <summary>Creates the border of a content control template, which takes the background, border and padding of the control.</summary>
    /// <returns>The factory of the border.</returns>
    internal static FrameworkElementFactory CreateContentBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        return border;
    }

    /// <summary>Creates a content presenter that takes the content alignments of the control as its alignments.</summary>
    /// <returns>The factory of the presenter.</returns>
    internal static FrameworkElementFactory CreateAlignedPresenter()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return presenter;
    }

    /// <summary>
    /// Creates the root of a check box or radio button template: a transparent grid whose first, automatically sized column holds the
    /// box with the option mark and whose second column holds the content.
    /// </summary>
    /// <returns>The factory of the grid.</returns>
    internal static FrameworkElementFactory CreateOptionRoot()
    {
        var root = new FrameworkElementFactory(typeof(Grid), TemplateRootName);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        var box = new FrameworkElementFactory(typeof(ColumnDefinition));
        box.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        root.AppendChild(box);
        var content = new FrameworkElementFactory(typeof(ColumnDefinition));
        content.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        root.AppendChild(content);
        return root;
    }

    /// <summary>
    /// Creates the border around the option mark of a check box or radio button, which takes the content alignments as its alignments
    /// and the border and background of the control.
    /// </summary>
    /// <param name="name">The name of the border.</param>
    /// <param name="margin">The margin, in XAML notation.</param>
    /// <returns>The factory of the border.</returns>
    internal static FrameworkElementFactory CreateOptionBorder(string name, string margin)
    {
        var border = new FrameworkElementFactory(typeof(Border), name);
        border.SetValue(FrameworkElement.MarginProperty, ParseThickness(margin));
        TemplateBind(border, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        TemplateBind(border, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        return border;
    }
}
