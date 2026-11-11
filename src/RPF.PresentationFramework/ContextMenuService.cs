// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the attached properties and events that attach a context menu to an element.</summary>
public static partial class ContextMenuService
{
    /// <summary>Identifies the context menu shown for an element.</summary>
    public static readonly DependencyProperty ContextMenuProperty = DependencyProperty.RegisterAttached(
        nameof(ContextMenu),
        typeof(ContextMenu),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None));

    /// <summary>Identifies the horizontal displacement of the context menu.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.RegisterAttached(
        "HorizontalOffset",
        typeof(double),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(0D));

    /// <summary>Identifies the vertical displacement of the context menu.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.RegisterAttached(
        "VerticalOffset",
        typeof(double),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(0D));

    /// <summary>Identifies whether the context menu has a drop shadow.</summary>
    public static readonly DependencyProperty HasDropShadowProperty = DependencyProperty.RegisterAttached(
        "HasDropShadow",
        typeof(bool),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the element the context menu is positioned relative to.</summary>
    public static readonly DependencyProperty PlacementTargetProperty = DependencyProperty.RegisterAttached(
        "PlacementTarget",
        typeof(UIElement),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the rectangle the context menu is positioned relative to.</summary>
    public static readonly DependencyProperty PlacementRectangleProperty = DependencyProperty.RegisterAttached(
        "PlacementRectangle",
        typeof(Rect),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(Rect.Empty));

    /// <summary>Identifies how the context menu is positioned.</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.RegisterAttached(
        "Placement",
        typeof(Primitives.PlacementMode),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(Primitives.PlacementMode.MousePoint));

    /// <summary>Identifies whether the context menu is shown for a disabled element.</summary>
    public static readonly DependencyProperty ShowOnDisabledProperty = DependencyProperty.RegisterAttached(
        "ShowOnDisabled",
        typeof(bool),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies whether the context menu is enabled for an element.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(ContextMenuService),
        new FrameworkPropertyMetadata(true));

    /// <summary>Gets the context menu of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The context menu.</returns>
    public static ContextMenu GetContextMenu(DependencyObject element) => (ContextMenu)Require(element).GetValue(ContextMenuProperty);

    /// <summary>Sets the context menu of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The context menu.</param>
    public static void SetContextMenu(DependencyObject element, ContextMenu value) => Require(element).SetValue(ContextMenuProperty, value);

    /// <summary>Gets the horizontal displacement of the context menu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The displacement.</returns>
    public static double GetHorizontalOffset(DependencyObject element) => (double)Require(element).GetValue(HorizontalOffsetProperty);

    /// <summary>Sets the horizontal displacement of the context menu.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The displacement.</param>
    public static void SetHorizontalOffset(DependencyObject element, double value) => Require(element).SetValue(HorizontalOffsetProperty, value);

    /// <summary>Gets the vertical displacement of the context menu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The displacement.</returns>
    public static double GetVerticalOffset(DependencyObject element) => (double)Require(element).GetValue(VerticalOffsetProperty);

    /// <summary>Sets the vertical displacement of the context menu.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The displacement.</param>
    public static void SetVerticalOffset(DependencyObject element, double value) => Require(element).SetValue(VerticalOffsetProperty, value);

    /// <summary>Gets whether the context menu has a drop shadow.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether a drop shadow is shown.</returns>
    public static bool GetHasDropShadow(DependencyObject element) => (bool)Require(element).GetValue(HasDropShadowProperty);

    /// <summary>Sets whether the context menu has a drop shadow.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether a drop shadow is shown.</param>
    public static void SetHasDropShadow(DependencyObject element, bool value) => Require(element).SetValue(HasDropShadowProperty, value);

    /// <summary>Gets the element the context menu is positioned relative to.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The placement target.</returns>
    public static UIElement GetPlacementTarget(DependencyObject element) => (UIElement)Require(element).GetValue(PlacementTargetProperty);

    /// <summary>Sets the element the context menu is positioned relative to.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The placement target.</param>
    public static void SetPlacementTarget(DependencyObject element, UIElement value) => Require(element).SetValue(PlacementTargetProperty, value);

    /// <summary>Gets the rectangle the context menu is positioned relative to.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The placement rectangle.</returns>
    public static Rect GetPlacementRectangle(DependencyObject element) => (Rect)Require(element).GetValue(PlacementRectangleProperty);

    /// <summary>Sets the rectangle the context menu is positioned relative to.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The placement rectangle.</param>
    public static void SetPlacementRectangle(DependencyObject element, Rect value) => Require(element).SetValue(PlacementRectangleProperty, value);

    /// <summary>Gets how the context menu is positioned.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The placement mode.</returns>
    public static Primitives.PlacementMode GetPlacement(DependencyObject element) => (Primitives.PlacementMode)Require(element).GetValue(PlacementProperty);

    /// <summary>Sets how the context menu is positioned.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The placement mode.</param>
    public static void SetPlacement(DependencyObject element, Primitives.PlacementMode value) => Require(element).SetValue(PlacementProperty, value);

    /// <summary>Gets whether the context menu is shown for a disabled element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the menu is shown while disabled.</returns>
    public static bool GetShowOnDisabled(DependencyObject element) => (bool)Require(element).GetValue(ShowOnDisabledProperty);

    /// <summary>Sets whether the context menu is shown for a disabled element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether the menu is shown while disabled.</param>
    public static void SetShowOnDisabled(DependencyObject element, bool value) => Require(element).SetValue(ShowOnDisabledProperty, value);

    /// <summary>Gets whether the context menu is enabled for an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the menu is enabled.</returns>
    public static bool GetIsEnabled(DependencyObject element) => (bool)Require(element).GetValue(IsEnabledProperty);

    /// <summary>Sets whether the context menu is enabled for an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether the menu is enabled.</param>
    public static void SetIsEnabled(DependencyObject element, bool value) => Require(element).SetValue(IsEnabledProperty, value);

    /// <summary>Checks the element argument.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The same element.</returns>
    private static DependencyObject Require(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element;
    }
}
