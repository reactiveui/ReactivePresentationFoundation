// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes a context menu request and the cursor position that caused it.</summary>
public sealed class ContextMenuEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ContextMenuEventArgs"/> class for a keyboard request.</summary>
    /// <param name="source">The element that raised the request.</param>
    /// <param name="opening">Whether the menu is opening, otherwise closing.</param>
    internal ContextMenuEventArgs(object source, bool opening)
        : this(source, opening, -1.0, -1.0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ContextMenuEventArgs"/> class.</summary>
    /// <param name="source">The element that raised the request.</param>
    /// <param name="opening">Whether the menu is opening, otherwise closing.</param>
    /// <param name="cursorLeft">The cursor horizontal position relative to the source.</param>
    /// <param name="cursorTop">The cursor vertical position relative to the source.</param>
    internal ContextMenuEventArgs(object source, bool opening, double cursorLeft, double cursorTop)
    {
        CursorLeft = cursorLeft;
        CursorTop = cursorTop;
        RoutedEvent = opening ? ContextMenuService.ContextMenuOpeningEvent : ContextMenuService.ContextMenuClosingEvent;
        Source = source;
    }

    /// <summary>Gets the horizontal position of the cursor relative to the source element, or -1 for a keyboard request.</summary>
    public double CursorLeft { get; }

    /// <summary>Gets the vertical position of the cursor relative to the source element, or -1 for a keyboard request.</summary>
    public double CursorTop { get; }

    /// <summary>Gets or sets the element whose context menu will be shown.</summary>
    internal DependencyObject? TargetElement { get; set; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) => ((ContextMenuEventHandler)genericHandler)(genericTarget, this);
}
