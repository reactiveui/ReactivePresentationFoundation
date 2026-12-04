// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using ObjCRuntime;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Reads the image and hot spot of an NSCursor pointer for <see cref="System.Windows.Interop.CursorInteropHelper"/>.</summary>
internal sealed partial class MacCursorHandleReader : INativeCursorHandleReader
{
    /// <summary>The bits in one colour component.</summary>
    private const int BitsPerComponent = 8;

    /// <inheritdoc />
    public bool TryRead(SafeHandle cursor, out int width, out int height, out int hotspotX, out int hotspotY, out byte[] bgra)
    {
        width = 0;
        height = 0;
        hotspotX = 0;
        hotspotY = 0;
        bgra = [];

        // objc_retain returns its argument, so the marshaller's counted reference to the handle yields the pointer, and the extra retain keeps the object alive while it is read.
        var retained = NativeMethods.Retain(cursor);
        if (retained == 0)
        {
            return false;
        }

        try
        {
            return Runtime.GetNSObject<NSCursor>(retained) is { } source && TryReadCursor(source, out width, out height, out hotspotX, out hotspotY, out bgra);
        }
        finally
        {
            NativeMethods.Release(retained);
        }
    }

    /// <summary>Draws the image of a cursor into straight BGRA pixels.</summary>
    /// <param name="source">The cursor.</param>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    /// <param name="hotspotX">Receives the horizontal hot spot.</param>
    /// <param name="hotspotY">Receives the vertical hot spot.</param>
    /// <param name="bgra">Receives the pixels.</param>
    /// <returns>Whether the cursor has an image that could be drawn.</returns>
    private static bool TryReadCursor(NSCursor source, out int width, out int height, out int hotspotX, out int hotspotY, out byte[] bgra)
    {
        width = 0;
        height = 0;
        hotspotX = 0;
        hotspotY = 0;
        bgra = [];
        var image = source.Image;
        var size = image.Size;
        var pixelWidth = (int)Math.Ceiling(size.Width);
        var pixelHeight = (int)Math.Ceiling(size.Height);
        if (pixelWidth <= 0 || pixelHeight <= 0)
        {
            return false;
        }

        var premultiplied = new byte[checked(pixelWidth * pixelHeight * MacPixels.BytesPerPixel)];
        var handle = GCHandle.Alloc(premultiplied, GCHandleType.Pinned);
        try
        {
            using var space = CGColorSpace.CreateDeviceRGB();
            using CGBitmapContext context = new(
                handle.AddrOfPinnedObject(),
                pixelWidth,
                pixelHeight,
                BitsPerComponent,
                pixelWidth * MacPixels.BytesPerPixel,
                space,
                CGBitmapFlags.PremultipliedFirst | CGBitmapFlags.ByteOrder32Little);
            var rect = new CGRect(0, 0, pixelWidth, pixelHeight);
            using var rendered = image.AsCGImage(ref rect, null, null);
            if (rendered is null)
            {
                return false;
            }

            context.DrawImage(rect, rendered);
        }
        finally
        {
            handle.Free();
        }

        width = pixelWidth;
        height = pixelHeight;
        hotspotX = (int)source.HotSpot.X;
        hotspotY = (int)source.HotSpot.Y;
        bgra = MacPixels.Unpremultiply(premultiplied);
        return true;
    }

    /// <summary>The Objective-C runtime calls that keep a cursor alive while it is read.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Retains an object.</summary>
        /// <param name="value">The object.</param>
        /// <returns>The same object, with one more reference.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_retain")]
        internal static partial nint Retain(SafeHandle value);

        /// <summary>Releases an object.</summary>
        /// <param name="value">The object.</param>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_release")]
        internal static partial void Release(nint value);
    }
}
