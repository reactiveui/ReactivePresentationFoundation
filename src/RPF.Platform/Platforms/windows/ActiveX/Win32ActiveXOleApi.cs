// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IActiveXOleApi"/>.</summary>
internal sealed unsafe class Win32ActiveXOleApi : IActiveXOleApi
{
    /// <summary>The pixels per inch that is assumed when the screen cannot be queried.</summary>
    private const int DefaultPixelsPerInch = 96;

    /// <summary>The pixels per inch of the screen, horizontally, read once.</summary>
    private int _logPixelsX;

    /// <summary>The pixels per inch of the screen, vertically, read once.</summary>
    private int _logPixelsY;

    /// <inheritdoc/>
    public int LogPixelsX => _logPixelsX != 0 ? _logPixelsX : _logPixelsX = ReadPixelsPerInch(ActiveXOle.LogPixelsXIndex);

    /// <inheritdoc/>
    public int LogPixelsY => _logPixelsY != 0 ? _logPixelsY : _logPixelsY = ReadPixelsPerInch(ActiveXOle.LogPixelsYIndex);

    /// <summary>Gets the shared instance.</summary>
    internal static Win32ActiveXOleApi Instance { get; } = new();

    /// <inheritdoc/>
    public int CreateInstance(Guid clsid, out nint unknown)
    {
        var iid = OleConstants.IUnknown;
        return UnsafeNativeMethods.CoCreateInstance(&clsid, 0, ActiveXOle.ServerContext, &iid, out unknown);
    }

    /// <inheritdoc/>
    public int Run(nint unknown) => UnsafeNativeMethods.OleRun(unknown);

    /// <inheritdoc/>
    public void SetParent(nint window, nint parent) => _ = UnsafeNativeMethods.SetParent(window, parent);

    /// <summary>Reads a capability of the screen device context.</summary>
    /// <param name="index">The capability.</param>
    /// <returns>The value, or 96 when the screen cannot be queried.</returns>
    private static int ReadPixelsPerInch(int index)
    {
        var context = UnsafeNativeMethods.GetDC(0);
        if (context == 0)
        {
            return DefaultPixelsPerInch;
        }

        try
        {
            var value = UnsafeNativeMethods.GetDeviceCaps(context, index);
            return value > 0 ? value : DefaultPixelsPerInch;
        }
        finally
        {
            _ = UnsafeNativeMethods.ReleaseDC(0, context);
        }
    }
}
