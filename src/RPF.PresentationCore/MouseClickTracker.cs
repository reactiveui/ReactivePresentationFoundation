// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Counts consecutive clicks of the primary mouse so double-click events can be raised.</summary>
internal static class MouseClickTracker
{
    /// <summary>The longest interval, in milliseconds, between clicks that still count as consecutive.</summary>
    private const int DoubleClickMilliseconds = 500;

    /// <summary>The largest pointer movement, in device-independent pixels, between consecutive clicks.</summary>
    private const double DoubleClickDistance = 2;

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

        var consecutive = _lastCount > 0
            && _lastButton == button
            && unchecked(timestamp - _lastTimestamp) is >= 0 and <= DoubleClickMilliseconds
            && Math.Abs(position.X - _lastPosition.X) <= DoubleClickDistance
            && Math.Abs(position.Y - _lastPosition.Y) <= DoubleClickDistance;
        _lastCount = consecutive ? _lastCount + 1 : 1;
        _lastButton = button;
        _lastTimestamp = timestamp;
        _lastPosition = position;
        return _lastCount;
    }
}
