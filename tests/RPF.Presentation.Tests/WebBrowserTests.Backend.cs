// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides a deterministic frontend-only browser contract fixture.</summary>
public sealed partial class WebBrowserTests
{
    /// <summary>Simulates view state without implementing or claiming a real browser engine.</summary>
    private sealed class TestBrowserBackend : IBrowserBackend
    {
        /// <inheritdoc/>
        public event EventHandler<BrowserNavigatingEventArgs>? Navigating;

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? Navigated;

        /// <inheritdoc/>
        public event EventHandler<BrowserNavigationEventArgs>? LoadCompleted;

        /// <inheritdoc/>
        public event EventHandler? FrameChanged;

        /// <inheritdoc/>
        public Uri? Source { get; private set; }

        /// <inheritdoc/>
        public bool CanGoBack => false;

        /// <inheritdoc/>
        public bool CanGoForward => false;

        /// <inheritdoc/>
        public object? Document => null;

        /// <inheritdoc/>
        public object? ObjectForScripting { get; set; }

        /// <inheritdoc/>
        public ImageSource? Frame { get; } = new RgbaBitmapSource(1, 1, new byte[4]);

        /// <summary>Gets the uncommitted navigation.</summary>
        internal BrowserNavigationRequest? PendingRequest { get; private set; }

        /// <summary>Gets whether engine processing is active.</summary>
        internal bool IsProcessingEngine { get; private set; }

        /// <summary>Gets the number of pumps.</summary>
        internal int PumpCount { get; private set; }

        /// <summary>Gets the number of disposals.</summary>
        internal int DisposeCount { get; private set; }

        /// <summary>Gets the last positive logical viewport.</summary>
        internal Size LastSize { get; private set; }

        /// <summary>Gets engine focus.</summary>
        internal bool Focused { get; private set; }

        /// <summary>Gets the last pointer packet.</summary>
        internal BrowserPointerEvent LastPointer { get; private set; }

        /// <summary>Gets the last key packet.</summary>
        internal BrowserKeyEvent LastKey { get; private set; }

        /// <summary>Gets the last text commit.</summary>
        internal string? LastText { get; private set; }

        /// <summary>Gets the last wheel packet.</summary>
        internal BrowserWheelEvent LastWheel { get; private set; }

        /// <inheritdoc/>
        public void Pump()
        {
            PumpCount++;
            IsProcessingEngine = true;
            var pending = PendingRequest;
            PendingRequest = null;
            if (pending is not null)
            {
                Source = pending.Uri;
            }

            IsProcessingEngine = false;
            if (pending is null)
            {
                return;
            }

            Navigated?.Invoke(this, new(pending.Uri));
            LoadCompleted?.Invoke(this, new(pending.Uri));
            FrameChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc/>
        public void Navigate(BrowserNavigationRequest request)
        {
            if (IsProcessingEngine)
            {
                throw new InvalidOperationException("Navigation during engine processing is not allowed.");
            }

            PendingRequest = request;
        }

        /// <inheritdoc/>
        public void NavigateToStream(Stream stream) => NavigateToString(string.Empty);

        /// <inheritdoc/>
        public void NavigateToString(string text) => PendingRequest = new(new("about:blank"), null, null, null);

        /// <inheritdoc/>
        public void GoBack() => throw new InvalidOperationException();

        /// <inheritdoc/>
        public void GoForward() => throw new InvalidOperationException();

        /// <inheritdoc/>
        public void Refresh(bool noCache) => PendingRequest = new(Source!, null, null, null);

        /// <inheritdoc/>
        public object? InvokeScript(string scriptName, object[] arguments) => arguments.Length;

        /// <inheritdoc/>
        public void Resize(Size size, double scale) => LastSize = size;

        /// <inheritdoc/>
        public void SetFocus(bool focused) => Focused = focused;

        /// <inheritdoc/>
        public void SendPointer(BrowserPointerEvent input) => LastPointer = input;

        /// <inheritdoc/>
        public bool SendKey(BrowserKeyEvent input)
        {
            LastKey = input;
            return true;
        }

        /// <inheritdoc/>
        public bool SendText(string text)
        {
            LastText = text;
            return true;
        }

        /// <inheritdoc/>
        public bool SendWheel(BrowserWheelEvent input)
        {
            LastWheel = input;
            return true;
        }

        /// <inheritdoc/>
        public void Dispose() => DisposeCount++;

        /// <summary>Raises a cancellable engine navigation for frontend contract checks.</summary>
        /// <param name="uri">The proposed URI.</param>
        /// <returns>Whether the engine navigation was canceled.</returns>
        public bool RequestEngineNavigation(Uri uri)
        {
            var args = new BrowserNavigatingEventArgs(uri, System.Windows.Navigation.NavigationMode.New);
            Navigating?.Invoke(this, args);
            return args.Cancel;
        }
    }
}
