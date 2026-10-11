// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Input;

/// <summary>Wheel handlers, outside-capture events and intermediate points of <see cref="Mouse"/>.</summary>
public static partial class Mouse
{
    /// <summary>Identifies the attached tunneling event raised when a button is pressed outside the element that captured the mouse.</summary>
    public static readonly RoutedEvent PreviewMouseDownOutsideCapturedElementEvent = EventManager.RegisterRoutedEvent(
        "PreviewMouseDownOutsideCapturedElement",
        RoutingStrategy.Tunnel,
        typeof(MouseButtonEventHandler),
        typeof(Mouse));

    /// <summary>Identifies the attached tunneling event raised when a button is released outside the element that captured the mouse.</summary>
    public static readonly RoutedEvent PreviewMouseUpOutsideCapturedElementEvent = EventManager.RegisterRoutedEvent(
        "PreviewMouseUpOutsideCapturedElement",
        RoutingStrategy.Tunnel,
        typeof(MouseButtonEventHandler),
        typeof(Mouse));

    /// <summary>Adds a handler for the bubbling mouse wheel event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler) => AddHandler(element, MouseWheelEvent, handler);

    /// <summary>Removes a handler for the bubbling mouse wheel event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler) => RemoveHandler(element, MouseWheelEvent, handler);

    /// <summary>Adds a handler for the tunneling mouse wheel event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler) => AddHandler(element, PreviewMouseWheelEvent, handler);

    /// <summary>Removes a handler for the tunneling mouse wheel event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseWheelHandler(DependencyObject element, MouseWheelEventHandler handler) => RemoveHandler(element, PreviewMouseWheelEvent, handler);

    /// <summary>Adds a handler for presses outside the element that captured the mouse.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseDownOutsideCapturedElementHandler(DependencyObject element, MouseButtonEventHandler handler) =>
        AddHandler(element, PreviewMouseDownOutsideCapturedElementEvent, handler);

    /// <summary>Removes a handler for presses outside the element that captured the mouse.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseDownOutsideCapturedElementHandler(DependencyObject element, MouseButtonEventHandler handler) =>
        RemoveHandler(element, PreviewMouseDownOutsideCapturedElementEvent, handler);

    /// <summary>Adds a handler for releases outside the element that captured the mouse.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseUpOutsideCapturedElementHandler(DependencyObject element, MouseButtonEventHandler handler) =>
        AddHandler(element, PreviewMouseUpOutsideCapturedElementEvent, handler);

    /// <summary>Removes a handler for releases outside the element that captured the mouse.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseUpOutsideCapturedElementHandler(DependencyObject element, MouseButtonEventHandler handler) =>
        RemoveHandler(element, PreviewMouseUpOutsideCapturedElementEvent, handler);

    /// <summary>Fills an array with the pointer positions reported since the previous mouse event.</summary>
    /// <param name="relativeTo">The element that the positions are relative to.</param>
    /// <param name="points">The array that receives the positions.</param>
    /// <returns>The number of positions written, newest first: zero for an empty array, otherwise at most 64 recent positions, or the current position only when none were recorded.</returns>
    public static int GetIntermediatePoints(IInputElement relativeTo, Point[] points)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        ArgumentNullException.ThrowIfNull(points);
        if (points.Length == 0)
        {
            return 0;
        }

        var device = PrimaryDevice;
        if (RPF.Presentation.Input.HostMouseHistory.Provider is { } provider && device.HistoryRoot() is { } root)
        {
            var supplied = provider.GetIntermediatePoints(root, points);
            for (var index = 0; index < supplied; index++)
            {
                points[index] = MouseGeometry.FromRoot(points[index], relativeTo);
            }

            if (supplied > 0)
            {
                return supplied;
            }
        }

        var recorded = device.CopyHistory(relativeTo, points);
        if (recorded > 0)
        {
            return recorded;
        }

        points[0] = GetPosition(relativeTo);
        return 1;
    }
}
