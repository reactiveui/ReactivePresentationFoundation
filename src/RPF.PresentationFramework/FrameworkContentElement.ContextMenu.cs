// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows;

/// <summary>Holds the context menu members of framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Identifies the context menu property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ContextMenuProperty =
#nullable restore annotations
        ContextMenuService.ContextMenuProperty.AddOwner(typeof(FrameworkContentElement), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the event raised when a context menu is about to open.</summary>
    public static readonly RoutedEvent ContextMenuOpeningEvent = RegisterContextMenuEvent(
        ContextMenuService.ContextMenuOpeningEvent,
        static (sender, e) => sender.OnContextMenuOpening(e));

    /// <summary>Identifies the event raised when a context menu has closed.</summary>
    public static readonly RoutedEvent ContextMenuClosingEvent = RegisterContextMenuEvent(
        ContextMenuService.ContextMenuClosingEvent,
        static (sender, e) => sender.OnContextMenuClosing(e));

    /// <summary>Occurs when a context menu is about to open for this content.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    public event ContextMenuEventHandler ContextMenuOpening { add => AddHandler(ContextMenuOpeningEvent, value); remove => RemoveHandler(ContextMenuOpeningEvent, value); }

    /// <summary>Occurs when a context menu for this content has closed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    public event ContextMenuEventHandler ContextMenuClosing { add => AddHandler(ContextMenuClosingEvent, value); remove => RemoveHandler(ContextMenuClosingEvent, value); }

    /// <summary>Gets or sets the context menu shown for this content.</summary>
#nullable disable annotations
    public ContextMenu ContextMenu
#nullable restore annotations
    {
        get => (ContextMenu)GetValue(ContextMenuProperty)!;
        set => SetValue(ContextMenuProperty, value);
    }

    /// <summary>Called when the context menu of the content opens.</summary>
    /// <param name="e">The context menu event.</param>
    protected virtual void OnContextMenuOpening(ContextMenuEventArgs e)
    {
    }

    /// <summary>Called when the context menu of the content closes.</summary>
    /// <param name="e">The context menu event.</param>
    protected virtual void OnContextMenuClosing(ContextMenuEventArgs e)
    {
    }

    /// <summary>Registers an owner of a context menu event that forwards to a virtual hook.</summary>
    /// <param name="serviceEvent">The attached event.</param>
    /// <param name="hook">The hook invoked on the receiving content.</param>
    /// <returns>The event.</returns>
    private static RoutedEvent RegisterContextMenuEvent(RoutedEvent serviceEvent, Action<FrameworkContentElement, ContextMenuEventArgs> hook)
    {
        var routed = serviceEvent.AddOwner(typeof(FrameworkContentElement));
        EventManager.RegisterClassHandler(
            typeof(FrameworkContentElement),
            routed,
            new ContextMenuEventHandler((sender, e) => hook((FrameworkContentElement)sender, e)));
        return routed;
    }
}
