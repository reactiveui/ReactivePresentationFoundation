// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (SetWindowChrome, _OnChromePropertyChangedThatRequiresRepaint).
namespace System.Windows.Shell;

/// <summary>Passes the repaint notification of a <see cref="WindowChrome"/> to its window without keeping the window alive, because a chrome can outlive the windows that use it.</summary>
internal sealed class WindowChromeRepaintForwarder
{
    /// <summary>The window that gets the notification.</summary>
    private readonly WeakReference<Window> _window;

    /// <summary>The chrome that raises the notification.</summary>
    private readonly WindowChrome _chrome;

    /// <summary>Initializes a new instance of the <see cref="WindowChromeRepaintForwarder"/> class and starts listening to the chrome.</summary>
    /// <param name="window">The window that gets the notification.</param>
    /// <param name="chrome">The chrome to listen to.</param>
    internal WindowChromeRepaintForwarder(Window window, WindowChrome chrome)
    {
        _window = new(window);
        _chrome = chrome;
        _chrome.PropertyChangedThatRequiresRepaint += OnRepaint;
    }

    /// <summary>Stops listening to the chrome.</summary>
    internal void Detach() => _chrome.PropertyChangedThatRequiresRepaint -= OnRepaint;

    /// <summary>Tells the window that the frame of its chrome changed.</summary>
    /// <param name="sender">The chrome.</param>
    /// <param name="args">The event data.</param>
    private void OnRepaint(object? sender, EventArgs args)
    {
        if (!_window.TryGetTarget(out var window))
        {
            return;
        }

        window.RepaintChrome();
    }
}
