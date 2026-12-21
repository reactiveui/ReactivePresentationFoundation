// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonWindowSmallIconConverter.cs.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Converts the icon of a window to the small variant of the icon that the window shows in its title bar.</summary>
public partial class RibbonWindowSmallIconConverter : IValueConverter
{
    /// <summary>The color depth Windows chooses icons for when the desktop has 256 colors, because it does not choose a 256 color icon then.</summary>
    private const int ReducedPaletteBitDepth = 4;

    /// <summary>The color depth of a desktop with 256 colors.</summary>
    private const int PaletteBitDepth = 8;

    /// <summary>The color depth assumed for an image that does not tell it.</summary>
    private const int AssumedBitDepth = 8;

    /// <summary>The color depth assumed for a desktop whose depth cannot be read, which is every desktop that is not Windows.</summary>
    private const int DefaultSystemBitDepth = 32;

    /// <summary>The factor that weighs a difference in color depth against a difference in size.</summary>
    private const int BitDepthWeight = 2;

    /// <summary>The factor that makes an image that is smaller than wanted worse than one that is bigger by the same amount.</summary>
    private const int SmallerImagePenalty = 2;

    /// <summary>The resolution of the image that is drawn for an image that is not an icon, which has one pixel to a unit.</summary>
    private const double PixelDpi = 96;

    /// <summary>The divisor that centers an image in a bitmap.</summary>
    private const double CenterDivisor = 2;

    /// <summary>The device capability of Windows that tells the number of bits that make a pixel.</summary>
    private const int BitsPerPixelCapability = 12;

    /// <summary>The device capability of Windows that tells the number of color planes.</summary>
    private const int PlanesCapability = 14;

    /// <summary>The color depth of the desktop, or zero before it was read.</summary>
    private static int _systemBitDepth;

    /// <summary>Returns the small variant of an icon, as far as there is one.</summary>
    /// <param name="value">The icon, an image source.</param>
    /// <param name="targetType">The type of the target property.</param>
    /// <param name="parameter">The parameter of the converter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The small variant, the icon itself when there is none, or null when the value is not an image source.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is ImageSource imageSource ? GetSmallIconImageSource(imageSource) ?? imageSource : null;
    }

    /// <summary>Not supported.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetType">The type of the source property.</param>
    /// <param name="parameter">The parameter of the converter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotImplementedException">Always, as in WPF.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF RibbonWindowSmallIconConverter.ConvertBack always throws NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF RibbonWindowSmallIconConverter.ConvertBack always throws NotImplementedException.")]
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();

    /// <summary>Finds the frame that matches the wanted size best, by the rules Windows uses to pick an icon.</summary>
    /// <param name="frames">The frames of an image.</param>
    /// <param name="size">The wanted size.</param>
    /// <param name="systemBitDepth">The color depth of the desktop.</param>
    /// <returns>The frame.</returns>
    internal static BitmapFrame GetBestMatch(ReadOnlyCollection<BitmapFrame> frames, Size size, int systemBitDepth)
    {
        var bestScore = int.MaxValue;
        var bestBpp = 0;
        var bestIndex = 0;
        var isBitmapIconDecoder = frames[0].Decoder is IconBitmapDecoder;
        for (var i = 0; i < frames.Count && bestScore != 0; ++i)
        {
            // For icons the thumbnail has the original depth, because the decoder of icons converts every icon to 32 bits.
            var currentIconBitDepth = isBitmapIconDecoder ? (frames[i].Thumbnail ?? frames[i]).Format.BitsPerPixel : frames[i].Format.BitsPerPixel;
            if (currentIconBitDepth == 0)
            {
                currentIconBitDepth = AssumedBitDepth;
            }

            var score = MatchImage(frames[i], size, currentIconBitDepth, systemBitDepth);
            if (score < bestScore || (score == bestScore && bestBpp < currentIconBitDepth))
            {
                bestIndex = i;
                bestBpp = currentIconBitDepth;
                bestScore = score;
            }
        }

        return frames[bestIndex];
    }

    /// <summary>
    /// Measures how far an image is from the wanted one; zero is an exact match. Differences in size count more than differences in color depth,
    /// and an image that is smaller than wanted counts twice as much as one that is bigger, since shrinking gives a better result than stretching.
    /// </summary>
    /// <param name="frame">The candidate.</param>
    /// <param name="size">The wanted size.</param>
    /// <param name="bpp">The color depth of the candidate.</param>
    /// <param name="systemBitDepth">The color depth of the desktop.</param>
    /// <returns>The distance.</returns>
    internal static int MatchImage(BitmapFrame frame, Size size, int bpp, int systemBitDepth) =>
        (BitDepthWeight * WeightedAbs(bpp, systemBitDepth, false)) + WeightedAbs(frame.PixelWidth, (int)size.Width, true) + WeightedAbs(frame.PixelHeight, (int)size.Height, true);

    /// <summary>Gets the distance between two numbers, which is made twice as big when the first is smaller and that is to be punished.</summary>
    /// <param name="valueHave">The number there is.</param>
    /// <param name="valueWant">The number that is wanted.</param>
    /// <param name="punishSmaller">Whether to punish a number that is smaller than wanted.</param>
    /// <returns>The distance.</returns>
    internal static int WeightedAbs(int valueHave, int valueWant, bool punishSmaller)
    {
        var diff = valueHave - valueWant;
        return diff < 0 ? (punishSmaller ? -SmallerImagePenalty : -1) * diff : diff;
    }

    /// <summary>Gets the color depth of the desktop, as Windows uses it to pick an icon.</summary>
    /// <returns>The color depth; 32 on a system that is not Windows.</returns>
    internal static int GetBitDepth()
    {
        if (_systemBitDepth == 0)
        {
            _systemBitDepth = OperatingSystem.IsWindows() ? ReadWindowsBitDepth() : DefaultSystemBitDepth;
        }

        return _systemBitDepth;
    }

    /// <summary>Creates a bitmap of a size from an image: the image is centered when it is smaller, and scaled to fit with its aspect ratio kept otherwise.</summary>
    /// <param name="img">The image.</param>
    /// <param name="renderSize">The size of the bitmap.</param>
    /// <returns>The bitmap.</returns>
    internal static BitmapSource GenerateBitmapSource(ImageSource img, Size renderSize)
    {
        var drawingDimensions = GetDrawingDimensions(img, renderSize);
        var dv = new DrawingVisual();
        var dc = dv.RenderOpen();
        dc.DrawImage(img, drawingDimensions);
        dc.Close();

        // Pbgra32 is all that RenderTargetBitmap supports; 96 dpi is right because the size is in pixels.
        var bmp = new RenderTargetBitmap((int)renderSize.Width, (int)renderSize.Height, PixelDpi, PixelDpi, PixelFormats.Pbgra32);
        bmp.Render(dv);
        return bmp;
    }

    /// <summary>Gets the rectangle an image is drawn in.</summary>
    /// <param name="img">The image.</param>
    /// <param name="renderSize">The size of the bitmap.</param>
    /// <returns>The rectangle.</returns>
    internal static Rect GetDrawingDimensions(ImageSource img, Size renderSize)
    {
        // There is no reason to assume that the wanted size is square.
        var renderRatio = renderSize.Width / renderSize.Height;
        var aspectRatio = img.Width / img.Height;
        if (img.Width <= renderSize.Width && img.Height <= renderSize.Height)
        {
            return new((renderSize.Width - img.Width) / CenterDivisor, (renderSize.Height - img.Height) / CenterDivisor, img.Width, img.Height);
        }

        if (renderRatio > aspectRatio)
        {
            var scaledRenderWidth = img.Width / img.Height * renderSize.Width;
            return new((renderSize.Width - scaledRenderWidth) / CenterDivisor, 0, scaledRenderWidth, renderSize.Height);
        }

        if (renderRatio < aspectRatio)
        {
            var scaledRenderHeight = img.Height / img.Width * renderSize.Height;
            return new(0, (renderSize.Height - scaledRenderHeight) / CenterDivisor, renderSize.Width, scaledRenderHeight);
        }

        return new(0, 0, renderSize.Width, renderSize.Height);
    }

    /// <summary>Reads the color depth of the desktop of Windows.</summary>
    /// <returns>The color depth, 4 when the desktop has 256 colors.</returns>
    private static int ReadWindowsBitDepth()
    {
        var desktop = NativeMethods.GetDC(IntPtr.Zero);
        try
        {
            var depth = NativeMethods.GetDeviceCaps(desktop, BitsPerPixelCapability) * NativeMethods.GetDeviceCaps(desktop, PlanesCapability);

            // Windows does not choose a 256 color icon on a desktop with 256 colors, because the palette flickers.
            return depth == PaletteBitDepth ? ReducedPaletteBitDepth : depth;
        }
        finally
        {
            _ = NativeMethods.ReleaseDC(IntPtr.Zero, desktop);
        }
    }

    /// <summary>Gets the small variant of an image, as the system would show it in a title bar.</summary>
    /// <param name="imageSource">The image.</param>
    /// <returns>The frame to show.</returns>
    private static BitmapFrame GetSmallIconImageSource(ImageSource imageSource)
    {
        var size = new Size(SystemParameters.SmallIconWidth, SystemParameters.SmallIconHeight);
        var asGoodAsItGets = false;
        if (imageSource is BitmapFrame { Decoder.Frames.Count: > 0 } source)
        {
            var best = GetBestMatch(source.Decoder.Frames, size, GetBitDepth());

            // A frame of a multi-frame icon is left to the system; an image that is not an icon is better rendered at the size, unless it fits.
            asGoodAsItGets = best.Decoder is IconBitmapDecoder || (best.PixelWidth == (int)size.Width && best.PixelHeight == (int)size.Height);
            imageSource = best;
        }

        return asGoodAsItGets ? (BitmapFrame)imageSource : BitmapFrame.Create(GenerateBitmapSource(imageSource, size));
    }

    /// <summary>Declares the functions of Windows the converter calls; they are only called on Windows.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the device context of a window.</summary>
        /// <param name="hwnd">The window, or zero for the screen.</param>
        /// <returns>The device context.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "GetDC")]
        internal static partial IntPtr GetDC(IntPtr hwnd);

        /// <summary>Gets a capability of a device.</summary>
        /// <param name="hdc">The device context.</param>
        /// <param name="index">The capability.</param>
        /// <returns>The value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("gdi32.dll", EntryPoint = "GetDeviceCaps")]
        internal static partial int GetDeviceCaps(IntPtr hdc, int index);

        /// <summary>Releases a device context.</summary>
        /// <param name="hwnd">The window.</param>
        /// <param name="hdc">The device context.</param>
        /// <returns>The nonzero value when the context was released.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "ReleaseDC")]
        internal static partial int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    }
}
