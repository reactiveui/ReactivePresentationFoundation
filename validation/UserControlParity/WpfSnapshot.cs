// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UserControlParity;

/// <summary>Writes a snapshot of a visual with the native WPF render target.</summary>
public static class Snapshot
{
    /// <summary>Gets the backend name recorded in the output.</summary>
    public static string BackendName => "WindowsWpf";

    /// <summary>Renders a laid-out visual to a PNG file.</summary>
    /// <param name="visual">The laid-out visual.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="path">The PNG path.</param>
    public static void Write(Visual visual, int width, int height, string path)
    {
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
