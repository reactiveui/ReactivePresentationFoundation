// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides rust wpf bootstrap behavior.</summary>
public static class RustWpfBootstrap
{
    /// <summary>Performs the initialize operation.</summary>
    public static void Initialize()
    {
        System.Windows.Media.TextServices.Measurer = new SkiaTextMeasurer();
        var imageDecoder = new SkiaImageDecoder();
        System.Windows.Media.ImageServices.Decoder = imageDecoder;
        System.Windows.Media.ImageServices.PngEncoder = imageDecoder;
        Clipboard.Backend = new RustClipboardBackend();
        RPF.Presentation.PresentationRuntime.HostFactory = new RustPresentationHostFactory();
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
