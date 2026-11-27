// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Builds arranged layouts and presses keys through the input manager for the keyboard navigation tests.</summary>
internal static class KeyboardNavigationFixtures
{
    /// <summary>The width and height of the surface a layout is arranged in.</summary>
    internal const double Surface = 600;

    /// <summary>The default width of a button.</summary>
    internal const double ButtonWidth = 60;

    /// <summary>The default height of a button.</summary>
    internal const double ButtonHeight = 30;

    /// <summary>Presses a key on an element through the input manager, as the platform hosts do.</summary>
    /// <param name="source">The element that receives the key.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys held with it.</param>
    /// <returns>The key down event, after it was routed and processed.</returns>
    internal static KeyEventArgs Press(UIElement source, Key key, ModifierKeys modifiers = ModifierKeys.None)
    {
        var down = new KeyEventArgs(key, modifiers) { RoutedEvent = Keyboard.KeyDownEvent, Source = source };
        _ = InputManager.Current.ProcessInput(down);
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key, modifiers) { RoutedEvent = Keyboard.KeyUpEvent, Source = source });
        return down;
    }

    /// <summary>Presses a key on the element that has keyboard focus.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys held with it.</param>
    /// <returns>The key down event.</returns>
    internal static KeyEventArgs Press(Key key, ModifierKeys modifiers = ModifierKeys.None) => Press((UIElement)Keyboard.FocusedElement, key, modifiers);

    /// <summary>Measures and arranges a root element on the surface.</summary>
    /// <typeparam name="TRoot">The type of the root.</typeparam>
    /// <param name="root">The root element.</param>
    /// <returns>The root.</returns>
    internal static TRoot Arrange<TRoot>(TRoot root)
        where TRoot : FrameworkElement
    {
        root.Measure(new(Surface, Surface));
        root.Arrange(new(0, 0, Surface, Surface));
        return root;
    }

    /// <summary>Adds a button of a given bounds to a canvas.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The button.</returns>
    internal static Button Place(Canvas canvas, double x, double y, double width = ButtonWidth, double height = ButtonHeight)
    {
        var button = new Button { Width = width, Height = height };
        Canvas.SetLeft(button, x);
        Canvas.SetTop(button, y);
        _ = canvas.Children.Add(button);
        return button;
    }

    /// <summary>Adds a button to a stack panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The button.</returns>
    internal static Button Stack(Panel panel)
    {
        var button = new Button { Width = ButtonWidth, Height = ButtonHeight };
        _ = panel.Children.Add(button);
        return button;
    }

    /// <summary>Reads the inherited flag that shows the keyboard cues, such as the underlines of the access keys.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element shows the keyboard cues.</returns>
    internal static bool ShowsKeyboardCues(DependencyObject element)
    {
        var property = (DependencyProperty)typeof(KeyboardNavigation).GetField("ShowKeyboardCuesProperty", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        return (bool)element.GetValue(property)!;
    }

    /// <summary>Reads whether an element shows the keyboard cues, which the system setting can force on.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element shows the keyboard cues.</returns>
    internal static bool ShowsKeyboardCuesEffectively(DependencyObject element) =>
        (bool)typeof(KeyboardNavigation).GetMethod("GetShowKeyboardCues", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [element])!;

    /// <summary>Sets whether the focus visual is always shown, whichever device was used last.</summary>
    /// <param name="value">The value.</param>
    internal static void SetAlwaysShowFocusVisual(bool value) =>
        typeof(KeyboardNavigation).GetProperty("AlwaysShowFocusVisual", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, value);

    /// <summary>Predicts the element a move reaches with the navigation modes of the tree view, which the arrow keys of a tree view use.</summary>
    /// <param name="source">The element focus moves from.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <returns>The predicted element, or null.</returns>
    internal static DependencyObject? PredictInTree(DependencyObject source, FocusNavigationDirection direction, bool treeViewNavigation)
    {
        var navigation = typeof(KeyboardNavigation).GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var method = typeof(KeyboardNavigation).GetMethod(
            "PredictFocusedElement",
            BindingFlags.Instance | BindingFlags.NonPublic,
            [typeof(DependencyObject), typeof(FocusNavigationDirection), typeof(bool), typeof(bool)])!;
        return (DependencyObject?)method.Invoke(navigation, [source, direction, treeViewNavigation, true]);
    }
}
