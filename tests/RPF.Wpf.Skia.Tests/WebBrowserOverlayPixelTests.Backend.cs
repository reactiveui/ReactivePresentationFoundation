// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Supplies a stable cached RGBA frame for renderer regression coverage.</summary>
public sealed partial class WebBrowserOverlayPixelTests
{
    /// <summary>Provides a deterministic blue browser frame without an engine dependency.</summary>
    private sealed class OverlayBrowserBackend : IBrowserBackend
    {
        /// <summary>The opaque blue channel value.</summary>
        private const byte Blue = byte.MaxValue;

        /// <summary>The opaque alpha channel value.</summary>
        private const byte Alpha = byte.MaxValue;

        /// <summary>The browser frame pixel width and height.</summary>
        private const int FrameDimension = 2;

        /// <inheritdoc />
        public event EventHandler<BrowserNavigatingEventArgs>? Navigating { add { } remove { } }

        /// <inheritdoc />
        public event EventHandler<BrowserNavigationEventArgs>? Navigated { add { } remove { } }

        /// <inheritdoc />
        public event EventHandler<BrowserNavigationEventArgs>? LoadCompleted { add { } remove { } }

        /// <inheritdoc />
        public event EventHandler? FrameChanged { add { } remove { } }

        /// <inheritdoc />
        public Uri? Source => null;

        /// <inheritdoc />
        public bool CanGoBack => false;

        /// <inheritdoc />
        public bool CanGoForward => false;

        /// <inheritdoc />
        public object? Document => null;

        /// <inheritdoc />
        public object? ObjectForScripting { get; set; }

        /// <inheritdoc />
        public ImageSource Frame { get; } = new RgbaBitmapSource(
            FrameDimension,
            FrameDimension,
            [
                0, 0, Blue, Alpha, 0, 0, Blue, Alpha,
                0, 0, Blue, Alpha, 0, 0, Blue, Alpha
            ]);

        /// <inheritdoc />
        public void Pump() { }

        /// <inheritdoc />
        public void Navigate(BrowserNavigationRequest request) { }

        /// <inheritdoc />
        public void NavigateToStream(Stream stream) { }

        /// <inheritdoc />
        public void NavigateToString(string text) { }

        /// <inheritdoc />
        public void GoBack() { }

        /// <inheritdoc />
        public void GoForward() { }

        /// <inheritdoc />
        public void Refresh(bool noCache) { }

        /// <inheritdoc />
        public object? InvokeScript(string scriptName, object[] arguments) => null;

        /// <inheritdoc />
        public void Resize(Size size, double scale) { }

        /// <inheritdoc />
        public void SetFocus(bool focused) { }

        /// <inheritdoc />
        public void SendPointer(BrowserPointerEvent input) { }

        /// <inheritdoc />
        public bool SendKey(BrowserKeyEvent input) => false;

        /// <inheritdoc />
        public bool SendText(string text) => false;

        /// <inheritdoc />
        public bool SendWheel(BrowserWheelEvent input) => false;

        /// <inheritdoc />
        public void Dispose() { }
    }
}
