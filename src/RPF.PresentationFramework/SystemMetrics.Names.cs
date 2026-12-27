// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Maps the metrics to the properties of <see cref="SystemParameters"/> they change.</summary>
internal static partial class SystemMetrics
{
    /// <summary>Adds the name of each property a metric changes to a list, without repeating a name.</summary>
    /// <param name="metric">The metric that changed.</param>
    /// <param name="names">The names so far.</param>
    private static void AddPropertyNames(SystemMetric metric, List<string> names)
    {
        AddOnce(names, PropertyName(metric));
        AddOnce(names, DerivedPropertyName(metric));
        if (metric is SystemMetric.ResizeFrameHorizontalBorderHeight or SystemMetric.ResizeFrameVerticalBorderWidth)
        {
            AddOnce(names, nameof(SystemParameters.WindowResizeBorderThickness));
        }
    }

    /// <summary>Adds a name to a list unless it is null or already there.</summary>
    /// <param name="names">The names so far.</param>
    /// <param name="name">The name; null for a metric that has no property.</param>
    private static void AddOnce(List<string> names, string? name)
    {
        if (name is null || names.Contains(name))
        {
            return;
        }

        names.Add(name);
    }

    /// <summary>Gets the name of a window dimension property.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The property name, or null.</returns>
    private static string? DimensionPropertyName(SystemMetric metric) => metric switch
    {
        SystemMetric.WindowCaptionHeight => nameof(SystemParameters.WindowCaptionHeight),
        SystemMetric.WindowCaptionButtonWidth => nameof(SystemParameters.WindowCaptionButtonWidth),
        SystemMetric.WindowCaptionButtonHeight => nameof(SystemParameters.WindowCaptionButtonHeight),
        SystemMetric.SmallWindowCaptionButtonWidth => nameof(SystemParameters.SmallWindowCaptionButtonWidth),
        SystemMetric.SmallWindowCaptionButtonHeight => nameof(SystemParameters.SmallWindowCaptionButtonHeight),
        SystemMetric.FixedFrameHorizontalBorderHeight => nameof(SystemParameters.FixedFrameHorizontalBorderHeight),
        SystemMetric.FixedFrameVerticalBorderWidth => nameof(SystemParameters.FixedFrameVerticalBorderWidth),
        SystemMetric.ResizeFrameHorizontalBorderHeight => nameof(SystemParameters.ResizeFrameHorizontalBorderHeight),
        SystemMetric.ResizeFrameVerticalBorderWidth => nameof(SystemParameters.ResizeFrameVerticalBorderWidth),
        SystemMetric.ThickHorizontalBorderHeight => nameof(SystemParameters.ThickHorizontalBorderHeight),
        SystemMetric.ThickVerticalBorderWidth => nameof(SystemParameters.ThickVerticalBorderWidth),
        SystemMetric.ThinHorizontalBorderHeight => nameof(SystemParameters.ThinHorizontalBorderHeight),
        SystemMetric.ThinVerticalBorderWidth => nameof(SystemParameters.ThinVerticalBorderWidth),
        SystemMetric.HorizontalScrollBarButtonWidth => nameof(SystemParameters.HorizontalScrollBarButtonWidth),
        SystemMetric.HorizontalScrollBarHeight => nameof(SystemParameters.HorizontalScrollBarHeight),
        SystemMetric.HorizontalScrollBarThumbWidth => nameof(SystemParameters.HorizontalScrollBarThumbWidth),
        SystemMetric.VerticalScrollBarButtonHeight => nameof(SystemParameters.VerticalScrollBarButtonHeight),
        SystemMetric.VerticalScrollBarThumbHeight => nameof(SystemParameters.VerticalScrollBarThumbHeight),
        SystemMetric.VerticalScrollBarWidth => nameof(SystemParameters.VerticalScrollBarWidth),
        SystemMetric.BorderWidth => nameof(SystemParameters.BorderWidth),
        SystemMetric.ScrollWidth => nameof(SystemParameters.ScrollWidth),
        SystemMetric.ScrollHeight => nameof(SystemParameters.ScrollHeight),
        SystemMetric.CaptionWidth => nameof(SystemParameters.CaptionWidth),
        SystemMetric.CaptionHeight => nameof(SystemParameters.CaptionHeight),
        SystemMetric.SmallCaptionWidth => nameof(SystemParameters.SmallCaptionWidth),
        SystemMetric.SmallCaptionHeight => nameof(SystemParameters.SmallCaptionHeight),
        SystemMetric.MenuWidth => nameof(SystemParameters.MenuWidth),
        SystemMetric.MenuHeight => nameof(SystemParameters.MenuHeight),

        _ => null,
    };

    /// <summary>Gets the property of <see cref="SystemParameters"/> that exposes a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The name of the property; null when the metric has none, because WPF does not expose it.</returns>
    private static string? PropertyName(SystemMetric metric) => metric switch
    {
        SystemMetric.PrimaryScreenWidth => nameof(SystemParameters.PrimaryScreenWidth),
        SystemMetric.PrimaryScreenHeight => nameof(SystemParameters.PrimaryScreenHeight),
        SystemMetric.VirtualScreenLeft => nameof(SystemParameters.VirtualScreenLeft),
        SystemMetric.VirtualScreenTop => nameof(SystemParameters.VirtualScreenTop),
        SystemMetric.VirtualScreenWidth => nameof(SystemParameters.VirtualScreenWidth),
        SystemMetric.VirtualScreenHeight => nameof(SystemParameters.VirtualScreenHeight),
        SystemMetric.WorkAreaLeft or SystemMetric.WorkAreaTop or SystemMetric.WorkAreaWidth or SystemMetric.WorkAreaHeight => nameof(SystemParameters.WorkArea),
        SystemMetric.FullPrimaryScreenWidth => nameof(SystemParameters.FullPrimaryScreenWidth),
        SystemMetric.FullPrimaryScreenHeight => nameof(SystemParameters.FullPrimaryScreenHeight),
        SystemMetric.MaximizedPrimaryScreenWidth => nameof(SystemParameters.MaximizedPrimaryScreenWidth),
        SystemMetric.MaximizedPrimaryScreenHeight => nameof(SystemParameters.MaximizedPrimaryScreenHeight),
        SystemMetric.MouseHoverTime => nameof(SystemParameters.MouseHoverTime),
        SystemMetric.MouseHoverWidth => nameof(SystemParameters.MouseHoverWidth),
        SystemMetric.MouseHoverHeight => nameof(SystemParameters.MouseHoverHeight),
        SystemMetric.MinimumHorizontalDragDistance => nameof(SystemParameters.MinimumHorizontalDragDistance),
        SystemMetric.MinimumVerticalDragDistance => nameof(SystemParameters.MinimumVerticalDragDistance),
        SystemMetric.WheelScrollLines => nameof(SystemParameters.WheelScrollLines),
        SystemMetric.KeyboardDelay => nameof(SystemParameters.KeyboardDelay),
        SystemMetric.KeyboardSpeed => nameof(SystemParameters.KeyboardSpeed),
        SystemMetric.KeyboardCues => nameof(SystemParameters.KeyboardCues),
        SystemMetric.CaretWidth => nameof(SystemParameters.CaretWidth),
        SystemMetric.SwapButtons => nameof(SystemParameters.SwapButtons),
        SystemMetric.IsMousePresent => nameof(SystemParameters.IsMousePresent),
        SystemMetric.IsMouseWheelPresent => nameof(SystemParameters.IsMouseWheelPresent),
        SystemMetric.IsPenWindows => nameof(SystemParameters.IsPenWindows),
        SystemMetric.IsTabletPC => nameof(SystemParameters.IsTabletPC),
        SystemMetric.MenuShowDelay => nameof(SystemParameters.MenuShowDelay),
        SystemMetric.ClientAreaAnimation => nameof(SystemParameters.ClientAreaAnimation),
        SystemMetric.MenuAnimation => nameof(SystemParameters.MenuAnimation),
        SystemMetric.ToolTipAnimation => nameof(SystemParameters.ToolTipAnimation),
        SystemMetric.ComboBoxAnimation => nameof(SystemParameters.ComboBoxAnimation),
        SystemMetric.MenuFade => nameof(SystemParameters.MenuFade),
        SystemMetric.ToolTipFade => nameof(SystemParameters.ToolTipFade),
        SystemMetric.SelectionFade => nameof(SystemParameters.SelectionFade),
        SystemMetric.ListBoxSmoothScrolling => nameof(SystemParameters.ListBoxSmoothScrolling),
        SystemMetric.MinimizeAnimation => nameof(SystemParameters.MinimizeAnimation),
        SystemMetric.UIEffects => nameof(SystemParameters.UIEffects),
        SystemMetric.MenuDropAlignment => nameof(SystemParameters.MenuDropAlignment),
        SystemMetric.CursorWidth => nameof(SystemParameters.CursorWidth),
        SystemMetric.CursorHeight => nameof(SystemParameters.CursorHeight),
        SystemMetric.IconWidth => nameof(SystemParameters.IconWidth),
        SystemMetric.IconHeight => nameof(SystemParameters.IconHeight),
        SystemMetric.SmallIconWidth => nameof(SystemParameters.SmallIconWidth),
        SystemMetric.SmallIconHeight => nameof(SystemParameters.SmallIconHeight),
        _ => DimensionPropertyName(metric),
    };

    /// <summary>Gets the property of <see cref="SystemParameters"/> that is computed from a metric as well.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The name of the property; null when no other property depends on the metric.</returns>
    private static string? DerivedPropertyName(SystemMetric metric) => metric switch
    {
        SystemMetric.ResizeFrameHorizontalBorderHeight or SystemMetric.ResizeFrameVerticalBorderWidth or SystemMetric.WindowCaptionHeight
            => nameof(SystemParameters.WindowNonClientFrameThickness),
        SystemMetric.MenuAnimation or SystemMetric.MenuFade => nameof(SystemParameters.MenuPopupAnimation),
        SystemMetric.ToolTipAnimation or SystemMetric.ToolTipFade => nameof(SystemParameters.ToolTipPopupAnimation),
        SystemMetric.ComboBoxAnimation => nameof(SystemParameters.ComboBoxPopupAnimation),
        _ => null,
    };
}
