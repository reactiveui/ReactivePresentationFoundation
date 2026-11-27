// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation;

/// <summary>Shows a splash screen image in a borderless transparent window of the portable runtime, which works wherever RPF windows work.</summary>
internal sealed class PortableSplashScreenPresenter : SplashScreenPresentation.IPresenter
{
    /// <summary>The bridge key under which the platform bootstrap publishes the pixels of one device-independent unit.</summary>
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>The scale used when the platform published none.</summary>
    private const double DefaultPixelsPerDip = 1;

    /// <inheritdoc/>
    public SplashScreenPresentation.ISurface? Present(ReadOnlySpan<byte> encodedImage, Assembly resourceAssembly, bool topMost)
    {
        var bitmap = BitmapSource.Decode(encodedImage);
        var scale = ReadPixelsPerDip();

        // WPF sizes the splash screen window to the pixels of the image, so the device-independent size divides by the display scale.
        var image = new Image
        {
            Source = bitmap,
            Stretch = Stretch.None,
            Width = bitmap.PixelWidth / scale,
            Height = bitmap.PixelHeight / scale,
        };
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = topMost,
            Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = image,
        };
        try
        {
            window.Show();
        }
        catch
        {
            window.Close();
            throw;
        }

        return new Surface(window, image);
    }

    /// <summary>Reads the display scale that the platform bootstrap published.</summary>
    /// <returns>The pixels per device-independent unit, or one when none was published.</returns>
    private static double ReadPixelsPerDip() =>
        AppContext.GetData(SystemPixelsPerDipKey) is double scale && double.IsFinite(scale) && scale > 0 ? scale : DefaultPixelsPerDip;

    /// <summary>A splash screen window shown by the portable presenter.</summary>
    /// <param name="window">The borderless window.</param>
    /// <param name="image">The image element that the window shows, whose opacity drives the fade.</param>
    private sealed class Surface(Window window, Image image) : SplashScreenPresentation.ISurface
    {
        /// <summary>The opacity byte of a fully opaque window.</summary>
        private const double OpaqueAlpha = 255;

        /// <summary>Whether the window was closed.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public bool TryActivate() => !_disposed && window.IsVisible;

        /// <inheritdoc/>
        public void SetOpacity(byte alpha)
        {
            if (_disposed)
            {
                return;
            }

            image.Opacity = alpha / OpaqueAlpha;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            window.Close();
        }
    }
}
