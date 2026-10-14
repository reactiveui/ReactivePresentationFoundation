// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides optional engine popup ownership outside the WPF compatibility surface.</summary>
public static class WebBrowserPopupExtensions
{
    /// <summary>Extends the browser with owner-thread popup policy and adoption.</summary>
    /// <param name="browser">The browser frontend.</param>
    extension(WebBrowser browser)
    {
        /// <summary>Sets acceptance of subsequent engine new-window requests; acceptance defaults to false.</summary>
        /// <param name="allow">Whether the engine may create child views for later adoption.</param>
        /// <exception cref="NotSupportedException">The configured backend does not support popup adoption.</exception>
        public void SetBrowserNewWindowPolicy(bool allow)
        {
            ArgumentNullException.ThrowIfNull(browser);
            browser.Frontend.SetNewWindowPolicy(allow);
        }

        /// <summary>Returns whether pumping has observed an engine close request.</summary>
        /// <returns>The observed engine closure state.</returns>
        /// <exception cref="NotSupportedException">The configured backend does not support popup adoption.</exception>
        public bool GetBrowserClosedState()
        {
            ArgumentNullException.ThrowIfNull(browser);
            return browser.Frontend.GetClosedState();
        }

        /// <summary>Returns the current engine closure state followed by owner-thread changes.</summary>
        /// <returns>The closure state stream.</returns>
        /// <exception cref="NotSupportedException">The configured backend does not support popup adoption.</exception>
        public IObservable<bool> ObserveBrowserClosure()
        {
            ArgumentNullException.ThrowIfNull(browser);
            return browser.Frontend.ObserveClosure();
        }

        /// <summary>Adopts an accepted child as an independently owned browser without navigating it.</summary>
        /// <param name="width">The physical viewport width accepted by the backend.</param>
        /// <param name="height">The physical viewport height accepted by the backend.</param>
        /// <param name="child">Receives the child browser; its view shares the application's browser runtime lifetime.</param>
        /// <returns>True when a child is adopted; false when none is pending.</returns>
        /// <exception cref="NotSupportedException">The configured backend does not support popup adoption.</exception>
        public bool TryTakeBrowserPopup(int width, int height, [NotNullWhen(true)] out WebBrowser? child)
        {
            ArgumentNullException.ThrowIfNull(browser);
            return browser.Frontend.TryTakePopup(width, height, out child);
        }
    }
}
