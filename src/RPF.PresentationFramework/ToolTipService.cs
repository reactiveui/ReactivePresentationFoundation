// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Schedules explanatory desktop surfaces from host pointer input on the owning dispatcher.</summary>
/// <remarks>Portable defaults are 400 ms before showing, 5000 ms of display, and 100 ms between adjacent tooltips.</remarks>
public static partial class ToolTipService
{
    /// <summary>Identifies the explanatory content.</summary>
    public static readonly DependencyProperty ToolTipProperty = DependencyProperty.RegisterAttached(nameof(ToolTip), typeof(object), typeof(ToolTipService), new(null, HandleSettingChanged));

    /// <summary>Identifies whether automatic hover presentation is enabled.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(ToolTipService), new(true, HandleSettingChanged));

    /// <summary>Identifies whether a disabled target can show explanatory content.</summary>
    public static readonly DependencyProperty ShowOnDisabledProperty = DependencyProperty.RegisterAttached(
        "ShowOnDisabled",
        typeof(bool),
        typeof(ToolTipService),
        new(false, HandleSettingChanged));

    /// <summary>Identifies the delay before showing, in milliseconds.</summary>
    public static readonly DependencyProperty InitialShowDelayProperty = DependencyProperty.RegisterAttached(
        "InitialShowDelay",
        typeof(int),
        typeof(ToolTipService),
        new(DefaultInitialShowDelay, HandleSettingChanged),
        static value => value is int delay
            && delay >= 0);

    /// <summary>Identifies the display duration, in milliseconds.</summary>
    public static readonly DependencyProperty ShowDurationProperty = DependencyProperty.RegisterAttached(
        "ShowDuration",
        typeof(int),
        typeof(ToolTipService),
        new(DefaultShowDuration, HandleSettingChanged),
        static value => value is int duration
            && duration >= 0);

    /// <summary>Identifies the adjacent-tooltip interval, in milliseconds.</summary>
    public static readonly DependencyProperty BetweenShowDelayProperty = DependencyProperty.RegisterAttached(
        "BetweenShowDelay",
        typeof(int),
        typeof(ToolTipService),
        new(DefaultBetweenShowDelay, HandleSettingChanged),
        static value => value is int delay
            && delay >= 0);

    /// <summary>Identifies the placement anchor.</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.RegisterAttached(
        "Placement",
        typeof(Primitives.PlacementMode),
        typeof(ToolTipService),
        new(Primitives.PlacementMode.Mouse, HandleSettingChanged),
        static value => value is Primitives.PlacementMode mode
            && Enum.IsDefined(mode));

    /// <summary>Identifies the optional placement reference.</summary>
    public static readonly DependencyProperty PlacementTargetProperty = DependencyProperty.RegisterAttached(
        "PlacementTarget",
        typeof(UIElement),
        typeof(ToolTipService),
        new(null, HandleSettingChanged));

    /// <summary>Identifies the target-relative placement rectangle.</summary>
    public static readonly DependencyProperty PlacementRectangleProperty = DependencyProperty.RegisterAttached(
        "PlacementRectangle",
        typeof(Rect),
        typeof(ToolTipService),
        new(default(Rect), HandleSettingChanged),
        static value => value is Rect rectangle
            && double.IsFinite(rectangle.X)
            && double.IsFinite(rectangle.Y)
            && double.IsFinite(rectangle.Right)
            && double.IsFinite(rectangle.Bottom)
            && rectangle.Width >= 0
            && rectangle.Height >= 0);

    /// <summary>Identifies the horizontal displacement.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.RegisterAttached(
        "HorizontalOffset",
        typeof(double),
        typeof(ToolTipService),
        new(0.0, HandleSettingChanged),
        static value => value is double offset
            && double.IsFinite(offset));

    /// <summary>Identifies the vertical displacement.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.RegisterAttached(
        "VerticalOffset",
        typeof(double),
        typeof(ToolTipService),
        new(0.0, HandleSettingChanged),
        static value => value is double offset
            && double.IsFinite(offset));

    /// <summary>Identifies whether the service currently presents a tooltip for an element.</summary>
    public static readonly DependencyProperty IsOpenProperty;

    /// <summary>The portable initial hover delay in milliseconds.</summary>
    private const int DefaultInitialShowDelay = 400;

    /// <summary>The portable display duration in milliseconds.</summary>
    private const int DefaultShowDuration = 5000;

    /// <summary>The portable interval allowing adjacent tooltips to open immediately.</summary>
    private const int DefaultBetweenShowDelay = 100;

    /// <summary>Authorizes the service's open-state notification.</summary>
    private static readonly DependencyPropertyKey IsOpenPropertyKey;

    /// <summary>Initializes static members of the <see cref="ToolTipService"/> class.</summary>
    static ToolTipService()
    {
        IsOpenPropertyKey = DependencyProperty.RegisterAttachedReadOnly("IsOpen", typeof(bool), typeof(ToolTipService), new(false));
        IsOpenProperty = IsOpenPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the explanatory content.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static object GetToolTip(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(ToolTipProperty);
    }

    /// <summary>Sets the explanatory content.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetToolTip(DependencyObject element, object value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipProperty, value);
    }

    /// <summary>Gets whether automatic hover presentation is enabled.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static bool GetIsEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsEnabledProperty)!;
    }

    /// <summary>Sets whether automatic hover presentation is enabled.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetIsEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsEnabledProperty, value);
    }

    /// <summary>Gets whether a disabled target can show explanatory content.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static bool GetShowOnDisabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ShowOnDisabledProperty)!;
    }

    /// <summary>Sets whether a disabled target can show explanatory content.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetShowOnDisabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowOnDisabledProperty, value);
    }

    /// <summary>Gets the delay before showing, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static int GetInitialShowDelay(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(InitialShowDelayProperty)!;
    }

    /// <summary>Sets the delay before showing, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetInitialShowDelay(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(InitialShowDelayProperty, value);
    }

    /// <summary>Gets the display duration, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static int GetShowDuration(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ShowDurationProperty)!;
    }

    /// <summary>Sets the display duration, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetShowDuration(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowDurationProperty, value);
    }

    /// <summary>Gets the adjacent-tooltip interval, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static int GetBetweenShowDelay(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(BetweenShowDelayProperty)!;
    }

    /// <summary>Sets the adjacent-tooltip interval, in milliseconds.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetBetweenShowDelay(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BetweenShowDelayProperty, value);
    }

    /// <summary>Gets the placement anchor.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static Primitives.PlacementMode GetPlacement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Primitives.PlacementMode)element.GetValue(PlacementProperty)!;
    }

    /// <summary>Sets the placement anchor.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetPlacement(DependencyObject element, Primitives.PlacementMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementProperty, value);
    }

    /// <summary>Gets the optional placement reference.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static UIElement GetPlacementTarget(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (UIElement)element.GetValue(PlacementTargetProperty);
    }

    /// <summary>Sets the optional placement reference.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetPlacementTarget(DependencyObject element, UIElement value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementTargetProperty, value);
    }

    /// <summary>Gets the target-relative placement rectangle.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static Rect GetPlacementRectangle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Rect)element.GetValue(PlacementRectangleProperty)!;
    }

    /// <summary>Sets the target-relative placement rectangle.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetPlacementRectangle(DependencyObject element, Rect value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementRectangleProperty, value);
    }

    /// <summary>Gets the horizontal displacement.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static double GetHorizontalOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(HorizontalOffsetProperty)!;
    }

    /// <summary>Sets the horizontal displacement.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetHorizontalOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HorizontalOffsetProperty, value);
    }

    /// <summary>Gets the vertical displacement.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>The attached property value.</returns>
    public static double GetVerticalOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(VerticalOffsetProperty)!;
    }

    /// <summary>Sets the vertical displacement.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetVerticalOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VerticalOffsetProperty, value);
    }

    /// <summary>Gets whether automatic explanatory content is currently presented.</summary>
    /// <param name="element">The explanatory content's target.</param>
    /// <returns>Whether that target owns the currently visible service tooltip.</returns>
    public static bool GetIsOpen(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsOpenProperty)!;
    }
}
