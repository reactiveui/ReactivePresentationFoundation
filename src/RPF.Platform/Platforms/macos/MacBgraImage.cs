// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Creates Cocoa images from the pixels the framework reads from an image source.</summary>
internal static class MacBgraImage
{
    /// <summary>The bits in one colour component.</summary>
    private const int BitsPerComponent = 8;

    /// <summary>Creates an image from pixels.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bgra">The pixels with straight alpha, four bytes each in the order blue, green, red, alpha.</param>
    /// <returns>The image, or null when Core Graphics cannot make one from the pixels.</returns>
    internal static NSImage? Create(int width, int height, byte[] bgra)
    {
        var pixels = MacPixels.Premultiply(bgra);
        using var space = CGColorSpace.CreateDeviceRGB();
        using CGBitmapContext context = new(pixels, width, height, BitsPerComponent, width * MacPixels.BytesPerPixel, space, CGBitmapFlags.PremultipliedFirst | CGBitmapFlags.ByteOrder32Little);
        using var image = context.ToImage();
        return image is null ? null : new NSImage(image, new CGSize(width, height));
    }

    /// <summary>Creates an image from an image source of the framework.</summary>
    /// <param name="source">The image source.</param>
    /// <returns>The image, or null when the source is not a raster image that can be read.</returns>
    internal static NSImage? From(ImageSource source) =>
        WindowIconPixels.TryRead(source, out var width, out var height, out var bgra) ? Create(width, height, bgra) : null;
}
