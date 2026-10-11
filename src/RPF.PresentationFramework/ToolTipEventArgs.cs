// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides data for events requesting that a tooltip open or close.</summary>
public sealed class ToolTipEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ToolTipEventArgs"/> class.</summary>
    /// <param name="opening">Whether the tooltip is opening rather than closing.</param>
    internal ToolTipEventArgs(bool opening)
    {
        if (opening)
        {
            RoutedEvent = ToolTipService.ToolTipOpeningEvent;
        }
        else
        {
            RoutedEvent = ToolTipService.ToolTipClosingEvent;
        }
    }

    /// <summary>Invokes the tooltip event handler.</summary>
    /// <param name="genericHandler">The delegate to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ToolTipEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
