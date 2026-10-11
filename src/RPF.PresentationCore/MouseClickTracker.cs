// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Counts consecutive clicks of the primary mouse so double-click events can be raised.</summary>
internal static class MouseClickTracker
{
    /// <summary>The longest interval, in milliseconds, between clicks that still count as consecutive, until the system setting is applied.</summary>
    private const int DefaultDoubleClickMilliseconds = 500;

    /// <summary>The largest pointer movement, in device-independent pixels, between consecutive clicks, until the system setting is applied.</summary>
    private const double DefaultDoubleClickDistance = 2;

    /// <summary>The longest interval, in milliseconds, between clicks that still count as consecutive.</summary>
    private static volatile int _doubleClickMilliseconds = DefaultDoubleClickMilliseconds;

    /// <summary>The largest horizontal pointer movement, in device-independent pixels, between consecutive clicks.</summary>
    private static double _doubleClickWidth = DefaultDoubleClickDistance;

    /// <summary>The largest vertical pointer movement, in device-independent pixels, between consecutive clicks.</summary>
    private static double _doubleClickHeight = DefaultDoubleClickDistance;

    /// <summary>Stores the most recent pressed button on each UI thread.</summary>
    [ThreadStatic]
    private static MouseButton _lastButton;

    /// <summary>Stores the timestamp of the most recent press on each UI thread.</summary>
    [ThreadStatic]
    private static int _lastTimestamp;

    /// <summary>Stores the position of the most recent press on each UI thread.</summary>
    [ThreadStatic]
    private static Point _lastPosition;

    /// <summary>Stores the count of the most recent press on each UI thread.</summary>
    [ThreadStatic]
    private static int _lastCount;

    /// <summary>Applies the double-click setting of the system.</summary>
    /// <param name="milliseconds">The longest interval between the clicks.</param>
    /// <param name="width">The largest horizontal movement between the clicks.</param>
    /// <param name="height">The largest vertical movement between the clicks.</param>
    internal static void Configure(int milliseconds, double width, double height)
    {
        _doubleClickMilliseconds = milliseconds;
        Volatile.Write(ref _doubleClickWidth, width);
        Volatile.Write(ref _doubleClickHeight, height);
    }

    /// <summary>Forgets the clicks of the calling thread, so that the next press counts as the first.</summary>
    internal static void Reset()
    {
        _lastCount = 0;
        _lastTimestamp = 0;
        _lastPosition = default;
        _lastButton = default;
    }

    /// <summary>Returns the click count for a button transition.</summary>
    /// <param name="button">The button that changed.</param>
    /// <param name="position">The pointer position.</param>
    /// <param name="timestamp">The input timestamp in milliseconds.</param>
    /// <param name="pressed">Whether the button went down.</param>
    /// <returns>The consecutive press count; a release reports the count of its press.</returns>
    internal static int Register(MouseButton button, Point position, int timestamp, bool pressed)
    {
        if (!pressed)
        {
            return Math.Max(1, _lastCount);
        }

        var elapsed = unchecked(timestamp - _lastTimestamp);
        var consecutive = _lastCount > 0
            && _lastButton == button
            && elapsed >= 0
            && elapsed <= _doubleClickMilliseconds
            && Math.Abs(position.X - _lastPosition.X) <= Volatile.Read(ref _doubleClickWidth)
            && Math.Abs(position.Y - _lastPosition.Y) <= Volatile.Read(ref _doubleClickHeight);
        _lastCount = consecutive ? _lastCount + 1 : 1;
        _lastButton = button;
        _lastTimestamp = timestamp;
        _lastPosition = position;
        return _lastCount;
    }
}
