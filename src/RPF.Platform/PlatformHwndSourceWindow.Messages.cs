// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform;

/// <summary>The window messages of a source window: the hooks of the source see them first, then the size and the resolution are reported.</summary>
internal sealed partial class PlatformHwndSourceWindow
{
    /// <summary>The bits of a message word parameter that hold the low word.</summary>
    private const int LowWordMask = 0xFFFF;

    /// <summary>The number of bits of a word.</summary>
    private const int WordBits = 16;

    /// <inheritdoc />
    public unsafe bool TryHandle(nint window, uint message, nuint wordParameter, nint longParameter, out nint result)
    {
        result = 0;
        var handled = false;
        var hookResult = _client.OnWindowMessage(window, unchecked((int)message), (nint)wordParameter, longParameter, ref handled);
        if (message == Win32.WmNonClientDestroy)
        {
            ReportDestroyed();
        }

        if (handled)
        {
            result = hookResult;
            return true;
        }

        if (message == Win32.WmSize)
        {
            ReportSize(unchecked((int)((nuint)longParameter & LowWordMask)), unchecked((int)(((nuint)longParameter >> WordBits) & LowWordMask)));
            return false;
        }

        return message == Win32.WmDpiChanged && ReportDpi(unchecked((int)(wordParameter & LowWordMask)), longParameter != 0 ? *(NativeRect*)longParameter : default);
    }

    /// <summary>Reports a new client size that a message carried.</summary>
    /// <param name="width">The client width in device pixels.</param>
    /// <param name="height">The client height in device pixels.</param>
    private void ReportSize(int width, int height)
    {
        if (_disposed || (width == _clientWidth && height == _clientHeight))
        {
            return;
        }

        _clientWidth = width;
        _clientHeight = height;
        _client.OnClientSizeChanged(width, height);
        _invalidated = true;
    }

    /// <summary>Reports a new resolution that a message carried.</summary>
    /// <param name="dpi">The new dots per inch.</param>
    /// <param name="suggested">The window rectangle in device pixels that the system suggests.</param>
    /// <returns>Whether the source handled the change, so the host does not move the window.</returns>
    private bool ReportDpi(int dpi, NativeRect suggested)
    {
        var scale = dpi / Win32.DefaultDpi;
        if (_disposed || dpi <= 0 || Math.Abs(scale - _scale) < ScaleTolerance)
        {
            return false;
        }

        var oldScale = _scale;
        _scale = scale;
        var bounds = new Rect(suggested.Left, suggested.Top, suggested.Width, suggested.Height);
        _invalidated = true;
        return _client.OnDpiChanged(oldScale, oldScale, scale, scale, bounds);
    }
}
