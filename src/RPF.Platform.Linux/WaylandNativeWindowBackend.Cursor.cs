// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Wayland;

namespace RPF.Platform.Linux;

/// <summary>Shows the mouse cursor of a window through the cursor-shape protocol.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeCursorBackend
{
    /// <inheritdoc />
    public bool SetCursor(ulong handle, CursorType type, byte[] customCursor)
    {
        ArgumentNullException.ThrowIfNull(customCursor);
        if (!_windows.TryGetValue(handle, out var window))
        {
            return false;
        }

        if (customCursor.Length != 0 && CursorFileDecoder.TryDecode(customCursor, out var decoded))
        {
            return Client().SetWindowCustomCursor(window, ToCustomCursor(decoded));
        }

        var custom = customCursor.Length != 0;
        return Client().SetWindowCursor(window, ShapeOf(custom ? CursorType.Arrow : type)) && !custom;
    }

    /// <summary>Gets the earlier of two waiting times, where a negative time means no limit.</summary>
    /// <param name="first">The first time in milliseconds.</param>
    /// <param name="second">The second time in milliseconds.</param>
    /// <returns>The earlier time, or a negative time when neither is limited.</returns>
    internal static int Earliest(int first, int second)
    {
        if (first < 0)
        {
            return second;
        }

        return second < 0 ? first : Math.Min(first, second);
    }

    /// <summary>Maps a decoded cursor file to the cursor that the Wayland client shows.</summary>
    /// <param name="decoded">The decoded cursor.</param>
    /// <returns>The cursor with the same images, order and timing.</returns>
    internal static WaylandCustomCursor ToCustomCursor(DecodedCursor decoded)
    {
        var frames = new WaylandCursorFrame[decoded.Frames.Length];
        for (var index = 0; index < frames.Length; index++)
        {
            var frame = decoded.Frames[index];
            frames[index] = new(frame.Width, frame.Height, frame.HotspotX, frame.HotspotY, frame.Bgra);
        }

        return new(frames, decoded.Sequence, decoded.DelaysMilliseconds);
    }

    /// <summary>Maps a predefined cursor to the closest shape of the cursor-shape protocol.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The protocol shape, or <see cref="CursorShapes.Hidden"/> for the cursor that hides the pointer.</returns>
    internal static uint ShapeOf(CursorType type) => type switch
    {
        CursorType.None => CursorShapes.Hidden,
        CursorType.No => CursorShapes.NotAllowed,
        CursorType.AppStarting or CursorType.ArrowCD => CursorShapes.Progress,
        CursorType.Cross or CursorType.Pen => CursorShapes.Crosshair,
        CursorType.Help => CursorShapes.Help,
        CursorType.IBeam => CursorShapes.Text,
        CursorType.SizeAll => CursorShapes.Move,
        CursorType.SizeNESW => CursorShapes.NorthEastSouthWestResize,
        CursorType.SizeNS or CursorType.ScrollNS => CursorShapes.NorthSouthResize,
        CursorType.SizeNWSE => CursorShapes.NorthWestSouthEastResize,
        CursorType.SizeWE or CursorType.ScrollWE => CursorShapes.EastWestResize,
        CursorType.Wait => CursorShapes.Wait,
        CursorType.Hand => CursorShapes.Pointer,
        CursorType.ScrollAll => CursorShapes.AllScroll,
        CursorType.ScrollN => CursorShapes.NorthResize,
        CursorType.ScrollS => CursorShapes.SouthResize,
        CursorType.ScrollW => CursorShapes.WestResize,
        CursorType.ScrollE => CursorShapes.EastResize,
        CursorType.ScrollNW => CursorShapes.NorthWestResize,
        CursorType.ScrollNE => CursorShapes.NorthEastResize,
        CursorType.ScrollSW => CursorShapes.SouthWestResize,
        CursorType.ScrollSE => CursorShapes.SouthEastResize,
        _ => CursorShapes.Default,
    };
}
