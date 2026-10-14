// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Provides a frontend-only pointer recording fixture.</summary>
public sealed partial class BrowserHoverInputTests
{
    /// <summary>Records pointer packets independently of native engine processing.</summary>
    private sealed class PointerBackend : IBrowserBackend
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
        public ImageSource? Frame => null;

        /// <summary>Gets the received pointer input.</summary>
        internal List<BrowserPointerEvent> Inputs { get; } = [];

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Navigate(BrowserNavigationRequest request) { }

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
        public bool SendKey(BrowserKeyEvent input) => false;

        /// <inheritdoc/>
        public bool SendText(string text) => false;

        /// <inheritdoc/>
        public bool SendWheel(BrowserWheelEvent input) => false;

        /// <inheritdoc/>
        public void Dispose() { }
    }
}
