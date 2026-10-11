// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides a frontend-only pointer recording fixture.</summary>
public sealed partial class BrowserOverlayRenderingTests
{
    /// <summary>The width of the one-pixel browser frame used by the fixture.</summary>
    private const int FrameWidth = 1;

    /// <summary>The height of the one-pixel browser frame used by the fixture.</summary>
    private const int FrameHeight = 1;

    /// <summary>The number of RGBA bytes in the fixture pixel.</summary>
    private const int RgbaBytesPerPixel = 4;

    /// <summary>Records pointer packets independently of native engine processing.</summary>
    private sealed class OverlayBackend : IBrowserBackend
    {
        /// <inheritdoc/>
        public event EventHandler<BrowserNavigatingEventArgs>? Navigating { add { } remove { } }

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? Navigated { add { } remove { } }

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? LoadCompleted { add { } remove { } }

        /// <inheritdoc/>
        public event EventHandler? FrameChanged { add { } remove { } }

        /// <inheritdoc/>
        public Uri? Source => null;

        /// <inheritdoc/>
        public bool CanGoBack => false;

        /// <inheritdoc/>
        public bool CanGoForward => false;

        /// <inheritdoc/>
        public object? Document => null;

        /// <inheritdoc/>
        public object? ObjectForScripting { get; set; }

        /// <inheritdoc/>
        public ImageSource? Frame { get; } = new RgbaBitmapSource(FrameWidth, FrameHeight, new byte[RgbaBytesPerPixel]);

        /// <summary>Gets the received pointer input.</summary>
        internal List<BrowserPointerEvent> Inputs { get; } = [];

        /// <summary>Gets the requested navigation.</summary>
        internal BrowserNavigationRequest? PendingRequest { get; private set; }

        /// <summary>Gets the physical key count.</summary>
        internal int KeyCount { get; private set; }

        /// <summary>Gets the committed text count.</summary>
        internal int TextCount { get; private set; }

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Navigate(BrowserNavigationRequest request) => PendingRequest = request;

        /// <inheritdoc/>
        public void NavigateToStream(Stream stream) { }

        /// <inheritdoc/>
        public void NavigateToString(string text) { }

        /// <inheritdoc/>
        public void GoBack() { }

        /// <inheritdoc/>
        public void GoForward() { }

        /// <inheritdoc/>
        public void Refresh(bool noCache) { }

        /// <inheritdoc/>
        public object? InvokeScript(string scriptName, object[] arguments) => null;

        /// <inheritdoc/>
        public void Resize(Size size, double scale) { }

        /// <inheritdoc/>
        public void SetFocus(bool focused) { }

        /// <inheritdoc/>
        public void SendPointer(BrowserPointerEvent input) => Inputs.Add(input);

        /// <inheritdoc/>
        public bool SendKey(BrowserKeyEvent input)
        {
            KeyCount++;
            return true;
        }

        /// <inheritdoc/>
        public bool SendText(string text)
        {
            TextCount++;
            return true;
        }

        /// <inheritdoc/>
        public bool SendWheel(BrowserWheelEvent input) => false;

        /// <inheritdoc/>
        public void Dispose() { }
    }
}
