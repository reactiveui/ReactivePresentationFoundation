// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

/// <summary>
/// Helps build the trees of the default templates in code. WPF reads these templates from the theme dictionary of the assembly; building
/// them in code needs no XAML reader and no reflection, which keeps the controls usable in a Native AOT application.
/// </summary>
internal static class TemplateTree
{
    /// <summary>The path from an element to a property of the object one of its properties holds, such as its ribbon.</summary>
    private const string TwoStepPath = "(0).(1)";

    /// <summary>The time in milliseconds before the tooltip of a ribbon control opens.</summary>
    private const int ToolTipInitialShowDelay = 900;

    /// <summary>The time in milliseconds the tooltip of a ribbon control stays open.</summary>
    private const int ToolTipShowDuration = 20_000;

    /// <summary>The time in milliseconds in which a second tooltip opens without a delay, which the ribbon does not use.</summary>
    private const int ToolTipBetweenShowDelay = 0;

    /// <summary>Gets the key of the margin of the large image of a ribbon control, which each default style defines in its resources.</summary>
    internal static ComponentResourceKey LargeImageMarginKey { get; } = new(typeof(Ribbon), "LargeImageMargin");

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
    internal static void Bind(DependencyObject target, DependencyProperty targetProperty, DependencyObject owner, DependencyProperty sourceProperty)
    {
        var binding = new Binding { Source = owner, Path = new(sourceProperty), Mode = BindingMode.OneWay };
        if (target is FrameworkElement element)
        {
            // The value has the precedence of the template, so that a trigger of the template can replace it, as with a template binding.
            _ = element.SetTemplateBinding(targetProperty, binding);
            return;
        }

        _ = BindingOperations.SetBinding(target, targetProperty, binding);
    }

    /// <summary>
    /// Creates the trigger of a default template that is active while the desktop uses high contrast. WPF's theme binds it to the
    /// static high contrast system parameter by name; here it is bound to the property that mirrors the parameter.
    /// </summary>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    internal static DataTrigger CreateHighContrastTrigger(params Setter[] setters)
    {
        var trigger = new DataTrigger { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = true };
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates the binding a style setter uses to take a value from the ribbon of the styled control.</summary>
    /// <param name="property">The property of the ribbon.</param>
    /// <returns>The binding.</returns>
    internal static Binding RibbonValue(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(TwoStepPath, RibbonControlService.RibbonProperty, property) };

    /// <summary>Adds the setters that give a ribbon control the tooltip timing all ribbon controls share.</summary>
    /// <param name="style">The default style of the control.</param>
    internal static void AddToolTipTiming(Style style)
    {
        style.Setters.Add(new Setter(ToolTipService.InitialShowDelayProperty, ToolTipInitialShowDelay));
        style.Setters.Add(new Setter(ToolTipService.ShowDurationProperty, ToolTipShowDuration));
        style.Setters.Add(new Setter(ToolTipService.BetweenShowDelayProperty, ToolTipBetweenShowDelay));
    }

    /// <summary>Creates a frozen brush of one color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The brush.</returns>
    internal static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a binding to a property of the element the binding is evaluated for.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    internal static Binding SelfBinding(DependencyProperty property) => new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(property) };

    /// <summary>Creates a binding to a property of the object a property of the evaluating element holds.</summary>
    /// <param name="property">The property of the element.</param>
    /// <param name="innerProperty">The property of the object it holds.</param>
    /// <returns>The binding.</returns>
    internal static Binding SelfBinding(DependencyProperty property, DependencyProperty innerProperty) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(TwoStepPath, property, innerProperty) };

    /// <summary>Creates a binding to a property of the templated parent of the element the binding is evaluated for.</summary>
    /// <param name="property">The property of the templated parent.</param>
    /// <returns>The binding.</returns>
    internal static Binding TemplatedParentBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(property) };

    /// <summary>Creates a binding to a property of the object a property of the templated parent holds.</summary>
    /// <param name="property">The property of the templated parent.</param>
    /// <param name="innerProperty">The property of the object it holds.</param>
    /// <returns>The binding.</returns>
    internal static Binding TemplatedParentBinding(DependencyProperty property, DependencyProperty innerProperty) =>
        new() { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(TwoStepPath, property, innerProperty) };

    /// <summary>Creates a trigger on a property of the templated control.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value the trigger is active for.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateTrigger(DependencyProperty property, object value, params Setter[] setters)
    {
        var trigger = new Trigger { Property = property, Value = value };
        AddSetters(trigger.Setters, setters);
        return trigger;
    }

    /// <summary>Creates a trigger on the value of a binding.</summary>
    /// <param name="binding">The binding.</param>
    /// <param name="value">The value the trigger is active for.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    internal static DataTrigger CreateDataTrigger(Binding binding, object value, params Setter[] setters)
    {
        var trigger = new DataTrigger { Binding = binding, Value = value };
        AddSetters(trigger.Setters, setters);
        return trigger;
    }

    /// <summary>Creates a trigger that is active while every one of its bindings has its value.</summary>
    /// <param name="conditions">The bindings with the values they must have.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    internal static MultiDataTrigger CreateMultiDataTrigger((Binding Binding, object Value)[] conditions, params Setter[] setters)
    {
        var trigger = new MultiDataTrigger();
        foreach (var (binding, value) in conditions)
        {
            trigger.Conditions.Add(new() { Binding = binding, Value = value });
        }

        AddSetters(trigger.Setters, setters);
        return trigger;
    }

    /// <summary>Adds setters to the collection of a trigger.</summary>
    /// <param name="collection">The collection.</param>
    /// <param name="setters">The setters.</param>
    private static void AddSetters(SetterBaseCollection collection, Setter[] setters)
    {
        foreach (var setter in setters)
        {
            collection.Add(setter);
        }
    }
}
