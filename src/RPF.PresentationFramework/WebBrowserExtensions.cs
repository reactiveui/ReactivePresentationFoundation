// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides engine-neutral host integration outside the WPF compatibility surface.</summary>
public static class WebBrowserExtensions
{
    /// <summary>Extends the browser frontend with host integration.</summary>
    /// <param name="browser">The browser frontend.</param>
    extension(WebBrowser browser)
    {
        /// <summary>Transfers ownership of an engine view to an uninitialized browser.</summary>
        /// <param name="backend">The independently owned backend.</param>
        public void AttachBackend(IBrowserBackend backend)
        {
            ArgumentNullException.ThrowIfNull(browser);
            browser.Frontend.Attach(backend);
        }

        /// <summary>Progresses engine work and dispatches completed notifications.</summary>
        public void PumpBrowser()
        {
            ArgumentNullException.ThrowIfNull(browser);
            browser.Frontend.Pump();
        }

        /// <summary>Returns the cached immutable browser frame.</summary>
        /// <returns>The cached frame.</returns>
        public ImageSource? GetBrowserFrame()
        {
            ArgumentNullException.ThrowIfNull(browser);
            return browser.Frontend.Frame;
        }

        /// <summary>Updates the browser's device scale.</summary>
        /// <param name="scale">The device pixels per logical pixel.</param>
        public void SetBrowserDeviceScale(double scale)
        {
            ArgumentNullException.ThrowIfNull(browser);
            browser.Frontend.SetDeviceScale(scale);
        }

        /// <summary>Delivers pointer input to a live browser view.</summary>
        /// <param name="input">The view-relative pointer input.</param>
        /// <returns>Whether the frontend is still available to receive input.</returns>
        public bool TrySendBrowserPointer(BrowserPointerEvent input)
        {
            ArgumentNullException.ThrowIfNull(browser);
            if (browser.Frontend.IsDisposed)
            {
                return false;
            }

            browser.Frontend.SendPointer(input);
            return true;
        }
    }
}
