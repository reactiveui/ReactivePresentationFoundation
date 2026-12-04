// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The answer of a window to the system gesture status query of Windows.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>Gets or sets the source that tells which features apply at a position; without one the defaults of Windows stay.</summary>
    internal INativeSystemGestureStatusSource? SystemGestureSource { get; set; }

    /// <summary>Answers <c>WM_TABLET_QUERYSYSTEMGESTURESTATUS</c> from the element under the position of the query.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The screen position, as signed words.</param>
    /// <returns>The bits that turn features off or on, or the default result when no source is set.</returns>
    private nint SystemGestureStatusQuery(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (SystemGestureSource is not { } source)
        {
            return Default(window, message, wordParameter, longParameter);
        }

        var point = new NativePoint { X = (short)(longParameter & ushort.MaxValue), Y = (short)((longParameter >> WordBits) & ushort.MaxValue) };
        if (UnsafeNativeMethods.ScreenToClient(Handle, &point) == 0)
        {
            return 0;
        }

        var scale = Scale;
        return (nint)WindowsSystemGestureStatus.ToAnswer(source.Query(new(point.X / scale, point.Y / scale)));
    }
}
