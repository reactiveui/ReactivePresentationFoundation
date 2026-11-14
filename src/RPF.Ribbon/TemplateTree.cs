// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace System.Windows.Controls.Ribbon;

/// <summary>
/// Helps build the trees of the default templates in code. WPF reads these templates from the theme dictionary of the assembly; building
/// them in code needs no XAML reader and no reflection, which keeps the controls usable in a Native AOT application.
/// </summary>
internal static class TemplateTree
{
    /// <summary>The path from an element to a property of the ribbon it belongs to.</summary>
    private const string RibbonValuePath = "(0).(1)";

    /// <summary>The time in milliseconds before the tooltip of a ribbon control opens.</summary>
    private const int ToolTipInitialShowDelay = 900;

    /// <summary>The time in milliseconds the tooltip of a ribbon control stays open.</summary>
    private const int ToolTipShowDuration = 20_000;

    /// <summary>The time in milliseconds in which a second tooltip opens without a delay, which the ribbon does not use.</summary>
    private const int ToolTipBetweenShowDelay = 0;

    /// <summary>Gives the root of a template tree the name scope its named elements are registered in.</summary>
    /// <param name="root">The root of the tree.</param>
    /// <returns>The name scope.</returns>
    internal static NameScope CreateNames(DependencyObject root)
    {
        var names = new NameScope();
        NameScope.SetNameScope(root, names);
        return names;
    }

    /// <summary>Names an element of a template tree, so that the control and the triggers of the template find it.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name.</param>
    /// <param name="element">The element to name.</param>
    /// <returns>The same element, named.</returns>
    internal static T Named<T>(NameScope names, string name, T element)
        where T : FrameworkElement
    {
        element.Name = name;
        names.RegisterName(name, element);
        return element;
    }

    /// <summary>Makes a property of an element of a template tree follow a property of the templated control, as a template binding does.</summary>
    /// <param name="target">The element.</param>
    /// <param name="targetProperty">The property of the element.</param>
    /// <param name="owner">The templated control.</param>
    /// <param name="sourceProperty">The property of the control.</param>
    internal static void Bind(DependencyObject target, DependencyProperty targetProperty, DependencyObject owner, DependencyProperty sourceProperty) =>
        _ = BindingOperations.SetBinding(target, targetProperty, new Binding { Source = owner, Path = new(sourceProperty), Mode = BindingMode.OneWay });

    /// <summary>Creates the binding a style setter uses to take a value from the ribbon of the styled control.</summary>
    /// <param name="property">The property of the ribbon.</param>
    /// <returns>The binding.</returns>
    internal static Binding RibbonValue(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(RibbonValuePath, RibbonControlService.RibbonProperty, property) };

    /// <summary>Adds the setters that give a ribbon control the tooltip timing all ribbon controls share.</summary>
    /// <param name="style">The default style of the control.</param>
    internal static void AddToolTipTiming(Style style)
    {
        style.Setters.Add(new Setter(ToolTipService.InitialShowDelayProperty, ToolTipInitialShowDelay));
        style.Setters.Add(new Setter(ToolTipService.ShowDurationProperty, ToolTipShowDuration));
        style.Setters.Add(new Setter(ToolTipService.BetweenShowDelayProperty, ToolTipBetweenShowDelay));
    }
}
