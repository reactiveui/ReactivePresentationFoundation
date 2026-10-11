// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_FixupTemplateIssues).
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Moves the root element of the template over the frame of the system that a window with a chrome keeps on its flagged edges.</summary>
public partial class Window
{
    /// <summary>Whether the margin of the root element was set by the chrome, so that it is taken back when the chrome no longer asks for it.</summary>
    private bool _chromeMarginApplied;

    /// <summary>Whether a fix-up of the template is queued.</summary>
    private bool _chromeFixupQueued;

    /// <summary>Gives the root element of the template the negative margin of the flagged edges of the chrome, or takes the margin back.</summary>
    internal void FixupChromeTemplate()
    {
        _chromeFixupQueued = false;
        if (Template is null)
        {
            return;
        }

        var chrome = WindowChrome.GetWindowChrome(this);
        var border = chrome is not null && _host is IWindowChromeFrameHost frameHost ? frameHost.GetNonClientFrameBorder() : default;
        var margin = chrome is null ? default : WindowChromeTemplateFixup.Margin(chrome.NonClientFrameEdges, border);
        if (margin == default && !_chromeMarginApplied)
        {
            return;
        }

        if (VisualTreeHelper.GetChildrenCount(this) == 0)
        {
            _ = ApplyTemplate();
        }

        if (VisualTreeHelper.GetChildrenCount(this) == 0 || VisualTreeHelper.GetChild(this, 0) is not FrameworkElement root)
        {
            return;
        }

        root.Margin = margin;
        _chromeMarginApplied = margin != default;
    }

    /// <summary>Queues a fix-up of the template after the template or the flow direction changed, once the new visual tree exists.</summary>
    private void QueueChromeFixup()
    {
        if (_chromeFixupQueued || (WindowChrome.GetWindowChrome(this) is null && !_chromeMarginApplied))
        {
            return;
        }

        _chromeFixupQueued = true;
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)FixupChromeTemplate);
    }
}
