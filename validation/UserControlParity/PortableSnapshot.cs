// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace UserControlParity;

/// <summary>Writes a snapshot of a visual with the portable RPF Skia renderer.</summary>
public static class Snapshot
{
    /// <summary>Gets the backend name recorded in the output.</summary>
    public static string BackendName => "RpfSkia";

    /// <summary>Renders a laid-out visual to a PNG file.</summary>
    /// <param name="visual">The laid-out visual.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="path">The PNG path.</param>
    public static void Write(Visual visual, int width, int height, string path)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.Create(path);
        data.SaveTo(stream);
    }
}
