// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides rust wpf bootstrap behavior.</summary>
public static class RustWpfBootstrap
{
    /// <summary>Identifies the internal default-scale bridge shared with text contracts.</summary>
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>The device-independent scale used when no system display is available.</summary>
    private const double DefaultPixelsPerDip = 1;

    /// <summary>The successful native query status.</summary>
    private const int SystemScaleSuccess = 0;

    /// <summary>The native status for an unavailable system display scale.</summary>
    private const int SystemScaleUnavailable = -4;

    /// <summary>Performs the initialize operation.</summary>
    public static void Initialize()
    {
        PublishSystemPixelsPerDip();
        System.Windows.Media.TextServices.Measurer = new SkiaTextMeasurer();
        var imageDecoder = new SkiaImageDecoder();
        System.Windows.Media.ImageServices.Decoder = imageDecoder;
        System.Windows.Media.ImageServices.PngEncoder = imageDecoder;
        Clipboard.Backend = new RustClipboardBackend();
        RPF.Presentation.PresentationRuntime.HostFactory = new RustPresentationHostFactory();
    }

    /// <summary>Publishes the platform scale before constructing text services.</summary>
    private static void PublishSystemPixelsPerDip()
    {
        var pixelsPerDip = DefaultPixelsPerDip;
        try
        {
            var status = NativeMethods.GetSystemScale(out var nativeScale);
            if (status == SystemScaleSuccess)
            {
                if (!double.IsFinite(nativeScale) || nativeScale <= 0)
                {
                    throw new InvalidOperationException("The native system text scale was not finite and positive.");
                }

                pixelsPerDip = nativeScale;
            }
            else if (status != SystemScaleUnavailable)
            {
                throw new InvalidOperationException($"The native system text scale query failed with status {status}.");
            }
        }
        catch (DllNotFoundException)
        {
            // Library-only and older deployments may not supply a native window backend.
        }
        catch (EntryPointNotFoundException)
        {
            // Older native assets predate the optional system-scale query.
        }

        AppContext.SetData(SystemPixelsPerDipKey, pixelsPerDip);
    }

    /// <summary>Provides rust presentation host factory behavior.</summary>
    private sealed class RustPresentationHostFactory : IPresentationHostFactory
    {
        /// <summary>Performs the create operation.</summary>
        /// <param name="window">The window value.</param>
        /// <returns>The operation result.</returns>
        public IWindowHost Create(Window window) => new RustWpfWindow(window);
    }
}
