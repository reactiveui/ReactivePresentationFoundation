// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides optional JavaScript dialog handling outside the WPF compatibility surface.</summary>
public static class WebBrowserDialogExtensions
{
    /// <summary>Extends the browser with script-dialog handling.</summary>
    /// <param name = "browser">The originating browser.</param>
    extension(WebBrowser browser)
    {
        /// <summary>Sets a synchronous owner-thread handler for script dialogs.</summary>
        /// <param name = "handler">The handler, or null to acknowledge alerts and cancel confirms and prompts.</param>
        /// <remarks>
        /// Present messages as untrusted web content. The handler must not reenter, navigate, pump, evaluate scripts,
        /// dispose this browser, close its owner or an ancestor window, or shut down the application or dispatcher.
        /// </remarks>
        public void SetBrowserDialogHandler(Func<BrowserDialogRequest, BrowserDialogResponse>? handler)
        {
            ArgumentNullException.ThrowIfNull(browser);
            browser.Frontend.SetDialogHandler(handler);
        }
    }
}
