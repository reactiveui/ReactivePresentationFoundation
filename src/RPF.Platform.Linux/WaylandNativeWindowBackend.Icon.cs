// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Platform.Linux;

/// <summary>Shows window icons through the xdg-toplevel-icon protocol of the compositor.</summary>
internal sealed partial class WaylandNativeWindowBackend
{
    /// <inheritdoc />
    public bool SetIcon(ulong handle, int width, int height, byte[]? bgra) =>
        _windows.TryGetValue(handle, out var window) && window.SetIcon(width, height, bgra);

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        // A compositor without the protocol shows no icon, which is not a failure of the request.
        if (!Client().SupportsToplevelIcons)
        {
            return 0;
        }

        return TryDecodeIcon(Encoding.UTF8.GetString(path), out var width, out var height, out var bgra) && window.SetIcon(width, height, bgra)
            ? 0
            : Unsupported;
    }

    /// <summary>Decodes an icon file through the registered image decoder.</summary>
    /// <param name="path">The path of the image file.</param>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    /// <param name="bgra">Receives the pixels as blue, green, red and alpha bytes with straight alpha.</param>
    /// <returns>Whether the file is an image of a usable size.</returns>
    private static bool TryDecodeIcon(string path, out int width, out int height, out byte[] bgra)
    {
        width = 0;
        height = 0;
        bgra = [];
        if (!File.Exists(path))
        {
            return false;
        }

        var image = System.Windows.Media.Imaging.BitmapSource.Decode(File.ReadAllBytes(path));
        return WindowIconPixels.TryRead(image, out width, out height, out bgra);
    }
}
