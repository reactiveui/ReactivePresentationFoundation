// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Reads the monitors and the size of the mouse cursor, which popup placement needs.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Lists the screens with their frames and visible frames in logical top-left screen coordinates.</summary>
    /// <returns>The screens, the one with the menu bar first.</returns>
    internal static NativeMonitor[] GetMonitors()
    {
        var screens = NSScreen.Screens;
        var primaryHeight = PrimaryScreenHeight();
        var monitors = new NativeMonitor[screens.Length];
        for (var index = 0; index < screens.Length; index++)
        {
            var frame = screens[index].Frame;
            var visible = screens[index].VisibleFrame;
            monitors[index] = new(
                new(frame.X, primaryHeight - (frame.Y + frame.Height), frame.Width, frame.Height),
                new(visible.X, primaryHeight - (visible.Y + visible.Height), visible.Width, visible.Height));
        }

        return monitors;
    }

    /// <summary>Reads the size of the mouse cursor that is shown now.</summary>
    /// <param name="size">Receives the size of the cursor image in points.</param>
    /// <param name="hotSpot">Receives the hot spot in points, counted from the top left corner of the image.</param>
    /// <returns>Whether AppKit has a cursor image.</returns>
    internal static bool TryGetCursorSize(out Size size, out Point hotSpot)
    {
        size = default;
        hotSpot = default;
        var cursor = NSCursor.CurrentCursor;
        var image = cursor?.Image;
        if (cursor is null || image is null)
        {
            return false;
        }

        var imageSize = image.Size;
        var hot = cursor.HotSpot;
        size = new(imageSize.Width, imageSize.Height);
        hotSpot = new(hot.X, hot.Y);
        return true;
    }
}
