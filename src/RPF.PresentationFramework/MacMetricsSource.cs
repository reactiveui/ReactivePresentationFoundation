// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the screens, the double click, the key repeat, the reduced motion setting and the system font of macOS.</summary>
internal sealed class MacMetricsSource : ISystemMetricsSource
{
    /// <summary>The framework that has the event, screen and font classes.</summary>
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";

    /// <summary>The number of displays that can be read at once.</summary>
    private const int DisplayCapacity = 16;

    /// <summary>The number of milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The family of the font of the interface: San Francisco has no installed family name, so the closest installed one stands in.</summary>
    private const string SystemFamily = "Helvetica Neue";

    /// <summary>The selector of the size of the font of the interface.</summary>
    private const string SystemSizeSelector = "systemFontSize";

    /// <summary>The selector of the size of the small font of the interface.</summary>
    private const string SmallSizeSelector = "smallSystemFontSize";

    /// <summary>The size of the font of the interface when AppKit does not tell, in points, which RPF uses as device-independent units.</summary>
    private const double FallbackSystemSize = 13;

    /// <summary>The size of the small font of the interface when AppKit does not tell.</summary>
    private const double FallbackSmallSize = 11;

    /// <summary>Whether AppKit is available.</summary>
    private readonly bool _available = NativeLibrary.TryLoad(AppKit, out _);

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        value = 0;
        if (!_available)
        {
            return false;
        }

        // The screen metrics are the first ones of the enumeration and the animation switches the last ones.
        if (metric <= SystemMetric.MaximizedPrimaryScreenHeight)
        {
            return TryGetScreenMetric(metric, out value);
        }

        if (metric is SystemMetric.WindowCaptionHeight or SystemMetric.CaptionHeight)
        {
            return TryGetCaptionHeight(out value);
        }

        if (metric is SystemMetric.VerticalScrollBarWidth or SystemMetric.HorizontalScrollBarHeight or SystemMetric.ScrollWidth or SystemMetric.ScrollHeight)
        {
            return TryGetScrollerThickness(out value);
        }

        return IsMotionMetric(metric) ? TryGetReducedMotion(out value) : TryGetInputMetric(metric, out value);
    }

    /// <inheritdoc/>
    public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
    {
        font = default;
        if (!_available || NativeMethods.GetObjectiveCClass("NSFont") is not (not 0 and var fontClass))
        {
            return false;
        }

        var small = role is SystemFontRole.Status or SystemFontRole.SmallCaption;
        var size = NativeMethods.SendObjectiveCDoubleMessage(fontClass, NativeMethods.RegisterObjectiveCSelector(small ? SmallSizeSelector : SystemSizeSelector));
        var fallback = small ? FallbackSmallSize : FallbackSystemSize;
        font = new(SystemFamily, size > 0 ? size : fallback, role == SystemFontRole.Caption ? FontWeights.SemiBold : FontWeights.Normal, FontStyles.Normal);
        return true;
    }

    /// <summary>Converts a rectangle of Cocoa, whose origin is the bottom left of the primary screen, to one whose origin is its top left.</summary>
    /// <param name="primaryHeight">The height of the primary screen.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The bottom edge, counted up from the bottom of the primary screen.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The rectangle as WPF counts it.</returns>
    internal static Rect FromCocoa(double primaryHeight, double x, double y, double width, double height) =>
        new(x, primaryHeight - (y + height), width, height);

    /// <summary>Checks whether a metric is an animation switch that the reduced motion setting turns off.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>True for the animations; the fade and smooth scrolling switches have no setting of their own.</returns>
    private static bool IsMotionMetric(SystemMetric metric) =>
        metric is >= SystemMetric.ClientAreaAnimation and <= SystemMetric.UIEffects
        && metric is not (SystemMetric.MenuFade or SystemMetric.ToolTipFade or SystemMetric.SelectionFade or SystemMetric.ListBoxSmoothScrolling);

    /// <summary>Measures a standard title bar without allocating or presenting a window.</summary>
    /// <param name="value">The difference between the upper edges in logical points.</param>
    /// <returns>Whether AppKit returned a positive height.</returns>
    private static bool TryGetCaptionHeight(out double value)
    {
        const nuint Titled = 1;
        const double ContentSize = 100;
        value = 0;
        var window = NativeMethods.GetObjectiveCClass("NSWindow");
        if (window == 0)
        {
            return false;
        }

        var selector = NativeMethods.RegisterObjectiveCSelector("frameRectForContentRect:styleMask:");
        var content = new NativeMethods.CoreGraphicsRect(0, 0, ContentSize, ContentSize);
        NativeMethods.CoreGraphicsRect frame;
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            NativeMethods.GetMacWindowFrameStret(out frame, window, selector, content, Titled);
        }
        else
        {
            frame = NativeMethods.GetMacWindowFrame(window, selector, content, Titled);
        }

        value = frame.Y + frame.Height - ContentSize;
        return double.IsFinite(value) && value > 0;
    }

    /// <summary>Reads the regular scroller thickness in the user's preferred overlay or legacy style.</summary>
    /// <param name="value">The thickness in logical points.</param>
    /// <returns>Whether AppKit returned a usable thickness.</returns>
    private static bool TryGetScrollerThickness(out double value)
    {
        const nuint Regular = 0;
        value = 0;
        var scroller = NativeMethods.GetObjectiveCClass("NSScroller");
        if (scroller == 0)
        {
            return false;
        }

        var preferred = NativeMethods.RegisterObjectiveCSelector("preferredScrollerStyle");
        var style = NativeMethods.SendObjectiveCMessage(scroller, preferred);
        var selector = NativeMethods.RegisterObjectiveCSelector("scrollerWidthForControlSize:scrollerStyle:");
        value = NativeMethods.GetScrollerWidth(scroller, selector, Regular, style);
        return double.IsFinite(value) && value > 0;
    }

    /// <summary>Reads a class property of NSEvent that is a time in seconds.</summary>
    /// <param name="property">The name of the property.</param>
    /// <param name="value">The time in milliseconds.</param>
    /// <returns>True when AppKit has the property.</returns>
    private static bool TryGetEventInterval(string property, out double value)
    {
        value = 0;
        if (NativeMethods.GetObjectiveCClass("NSEvent") is not (not 0 and var eventClass))
        {
            return false;
        }

        var seconds = NativeMethods.SendObjectiveCDoubleMessage(eventClass, NativeMethods.RegisterObjectiveCSelector(property));
        value = seconds * MillisecondsPerSecond;
        return seconds > 0;
    }

    /// <summary>Reads the double click and the key repeat.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when AppKit has the metric.</returns>
    private static bool TryGetInputMetric(SystemMetric metric, out double value)
    {
        value = 0;
        switch (metric)
        {
            case SystemMetric.DoubleClickTime:
                return TryGetEventInterval("doubleClickInterval", out value);

            case SystemMetric.KeyboardDelay:
            {
                var found = TryGetEventInterval("keyRepeatDelay", out var delay);
                value = LinuxMetricsSource.ToKeyboardDelay(delay);
                return found;
            }

            case SystemMetric.KeyboardSpeed:
            {
                var found = TryGetEventInterval("keyRepeatInterval", out var interval);
                value = LinuxMetricsSource.ToKeyboardSpeed(interval);
                return found;
            }

            default:
                return false;
        }
    }

    /// <summary>Reads whether the user asked for less motion.</summary>
    /// <param name="value">1 when the animations are on, 0 when the user asked to reduce motion.</param>
    /// <returns>True when macOS answered.</returns>
    private static bool TryGetReducedMotion(out double value)
    {
        value = 0;
        if (NativeMethods.GetObjectiveCClass("NSWorkspace") is not (not 0 and var workspaceClass))
        {
            return false;
        }

        var workspace = NativeMethods.SendObjectiveCMessage(workspaceClass, NativeMethods.RegisterObjectiveCSelector("sharedWorkspace"));
        if (workspace == 0)
        {
            return false;
        }

        var reduce = NativeMethods.SendObjectiveCBooleanMessage(workspace, NativeMethods.RegisterObjectiveCSelector("accessibilityDisplayShouldReduceMotion"));
        value = reduce ? 0 : 1;
        return true;
    }

    /// <summary>Reads a metric of the screens.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value in points.</param>
    /// <returns>True when macOS answered.</returns>
    private static bool TryGetScreenMetric(SystemMetric metric, out double value)
    {
        var main = NativeMethods.GetDisplayBounds(NativeMethods.GetMainDisplay());
        var work = GetWorkArea(main);
        var union = GetVirtualBounds(main);
        value = metric switch
        {
            SystemMetric.PrimaryScreenWidth => main.Width,
            SystemMetric.PrimaryScreenHeight => main.Height,
            SystemMetric.VirtualScreenLeft => union.Left,
            SystemMetric.VirtualScreenTop => union.Top,
            SystemMetric.VirtualScreenWidth => union.Width,
            SystemMetric.VirtualScreenHeight => union.Height,
            SystemMetric.WorkAreaLeft => work.Left,
            SystemMetric.WorkAreaTop => work.Top,
            SystemMetric.WorkAreaWidth or SystemMetric.FullPrimaryScreenWidth or SystemMetric.MaximizedPrimaryScreenWidth => work.Width,
            _ => work.Height,
        };

        return true;
    }

    /// <summary>Gets the rectangle that contains all active displays.</summary>
    /// <param name="main">The bounds of the main display, which is the answer when the list of displays cannot be read.</param>
    /// <returns>The union of the bounds.</returns>
    private static Rect GetVirtualBounds(in NativeMethods.CoreGraphicsRect main)
    {
        var union = new Rect(main.X, main.Y, main.Width, main.Height);
        Span<uint> displays = stackalloc uint[DisplayCapacity];
        if (NativeMethods.GetActiveDisplays(DisplayCapacity, ref MemoryMarshal.GetReference(displays), out var count) != 0)
        {
            return union;
        }

        for (var index = 0; index < Math.Min(count, DisplayCapacity); index++)
        {
            var bounds = NativeMethods.GetDisplayBounds(displays[index]);
            union.Union(new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
        }

        return union;
    }

    /// <summary>Gets the area of the primary screen that is not covered by the menu bar and the dock.</summary>
    /// <param name="main">The bounds of the main display, which is the answer when AppKit does not tell.</param>
    /// <returns>The work area in the coordinates of WPF.</returns>
    private static Rect GetWorkArea(in NativeMethods.CoreGraphicsRect main)
    {
        var whole = new Rect(main.X, main.Y, main.Width, main.Height);
        if (NativeMethods.GetObjectiveCClass("NSScreen") is not (not 0 and var screenClass))
        {
            return whole;
        }

        var screens = NativeMethods.SendObjectiveCMessage(screenClass, NativeMethods.RegisterObjectiveCSelector("screens"));
        var first = screens == 0 ? 0 : NativeMethods.SendObjectiveCIndexMessage(screens, NativeMethods.RegisterObjectiveCSelector("objectAtIndex:"), 0);
        if (first == 0)
        {
            return whole;
        }

        var selector = NativeMethods.RegisterObjectiveCSelector("visibleFrame");
        var visible = default(NativeMethods.CoreGraphicsRect);
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            NativeMethods.SendObjectiveCRectStretMessage(out visible, first, selector);
        }
        else
        {
            visible = NativeMethods.SendObjectiveCRectMessage(first, selector);
        }

        return FromCocoa(main.Height, visible.X, visible.Y, visible.Width, visible.Height);
    }
}
