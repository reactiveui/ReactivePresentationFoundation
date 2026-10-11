// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Helps the tests of the application menu and its items: it prepares controls, finds the parts of their templates and reaches their internal members.</summary>
internal static class RibbonApplicationMenuScene
{
    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags InternalInstance = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Gives a control its default style and builds the visual tree of its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control.</param>
    /// <returns>The same control, with its template applied.</returns>
    internal static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a part of the template of a control.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    internal static T Find<T>(Control control, string name)
        where T : FrameworkElement => (T)control.Template!.FindName(name, control)!;

    /// <summary>Finds the presenter of the header in the grid of the columns of an item.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The presenter.</returns>
    internal static ContentPresenter FindPresenter(Grid grid)
    {
        foreach (var child in grid.Children)
        {
            if (child is ContentPresenter presenter)
            {
                return presenter;
            }
        }

        throw new InvalidOperationException("The grid has no presenter.");
    }

    /// <summary>Reads the milliseconds an item waits additionally before it closes its submenu.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The milliseconds.</returns>
    internal static int CloseBufferOf(object item) => Internal<int>(item, "CloseSubmenuTimerDelayBuffer");

    /// <summary>Gives an application menu item or an application split menu item its level, the way the menu that generated it does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="level">The level.</param>
    internal static void SetLevel(Control item, RibbonApplicationMenuItemLevel level) =>
        item.GetType().GetProperty(nameof(RibbonApplicationMenuItem.Level))!.GetSetMethod(true)!.Invoke(item, [level]);

    /// <summary>Reads an internal property of an object.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    internal static T? Internal<T>(object target, string name)
    {
        for (var type = target.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetProperty(name, InternalInstance | BindingFlags.DeclaredOnly) is { } property)
            {
                return (T?)property.GetValue(target);
            }
        }

        return default;
    }

    /// <summary>Makes a menu item highlighted, the way a selection does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is highlighted.</param>
    internal static void SetHighlighted(MenuItem item, bool value) =>
        _ = typeof(MenuItem).GetMethod("SetHighlight", InternalInstance)!.Invoke(item, [value]);

    /// <summary>Makes a menu item pressed the way the mouse does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is pressed.</param>
    internal static void SetPressed(MenuItem item, bool value) =>
        typeof(MenuItem).GetProperty(nameof(MenuItem.IsPressed))!.GetSetMethod(true)!.Invoke(item, [value]);

    /// <summary>Asks an items control whether it applies the style of its items to a container.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="container">The container.</param>
    /// <returns>True when the style is applied.</returns>
    internal static bool AppliesItemContainerStyle(ItemsControl owner, DependencyObject container) =>
        (bool)typeof(ItemsControl).GetMethod("ShouldApplyItemContainerStyle", InternalInstance)!.Invoke(owner, [container, new object()])!;

    /// <summary>Raises a key press at an element.</summary>
    /// <param name="target">The element that receives the key.</param>
    /// <param name="key">The key.</param>
    /// <param name="source">The element the key press comes from; the target when null.</param>
    /// <returns>The event data.</returns>
    internal static KeyEventArgs PressKey(UIElement target, Key key, DependencyObject? source = null)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = source ?? target };
        target.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises a key press as a preview, the way the keyboard does before it reaches the focused element.</summary>
    /// <param name="target">The element that receives the key.</param>
    /// <param name="key">The key.</param>
    /// <param name="source">The element the key press comes from; the target when null.</param>
    /// <returns>The event data.</returns>
    internal static KeyEventArgs PreviewKey(UIElement target, Key key, DependencyObject? source = null)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.PreviewKeyDownEvent, Source = source ?? target };
        target.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises a mouse event at an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="routedEvent">The event: the mouse enters or leaves.</param>
    internal static void RaiseMouse(UIElement target, RoutedEvent routedEvent) =>
        target.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = routedEvent });

    /// <summary>Selects a template with a root of one type for every item.</summary>
    /// <param name="rootType">The type of the root.</param>
    internal sealed class FixedSelector(Type rootType) : ItemContainerTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl)
        {
            var template = new DataTemplate { VisualTree = new(rootType) };
            template.Seal();
            return template;
        }
    }
}
