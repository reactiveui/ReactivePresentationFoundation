// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows;

/// <summary>Holds the context menu members of a framework element.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the context menu property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ContextMenuProperty =
#nullable restore annotations
        ContextMenuService.ContextMenuProperty.AddOwner(typeof(FrameworkElement), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the event raised when a context menu is about to open.</summary>
    public static readonly RoutedEvent ContextMenuOpeningEvent = RegisterContextMenuEvent(
        ContextMenuService.ContextMenuOpeningEvent,
        static (sender, e) => sender.OnContextMenuOpening(e));

    /// <summary>Identifies the event raised when a context menu has closed.</summary>
    public static readonly RoutedEvent ContextMenuClosingEvent = RegisterContextMenuEvent(
        ContextMenuService.ContextMenuClosingEvent,
        static (sender, e) => sender.OnContextMenuClosing(e));

    /// <summary>Occurs when a context menu is about to open for this element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    public event ContextMenuEventHandler ContextMenuOpening { add => AddHandler(ContextMenuOpeningEvent, value); remove => RemoveHandler(ContextMenuOpeningEvent, value); }

    /// <summary>Occurs when a context menu for this element has closed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "Preserves the public WPF ContextMenuEventHandler contract.")]
    public event ContextMenuEventHandler ContextMenuClosing { add => AddHandler(ContextMenuClosingEvent, value); remove => RemoveHandler(ContextMenuClosingEvent, value); }

    /// <summary>Gets or sets the context menu shown for this element.</summary>
#nullable disable annotations
    public ContextMenu ContextMenu
#nullable restore annotations
    {
        get => (ContextMenu)GetValue(ContextMenuProperty)!;
        set => SetValue(ContextMenuProperty, value);
    }

    /// <summary>Registers an owner of a context menu event that forwards to a virtual hook.</summary>
    /// <param name="serviceEvent">The attached event.</param>
    /// <param name="hook">The hook invoked on the receiving element.</param>
    /// <returns>The event.</returns>
    private static RoutedEvent RegisterContextMenuEvent(RoutedEvent serviceEvent, Action<FrameworkElement, ContextMenuEventArgs> hook)
    {
        var routed = serviceEvent.AddOwner(typeof(FrameworkElement));
        EventManager.RegisterClassHandler(
            typeof(FrameworkElement),
            routed,
            new ContextMenuEventHandler((sender, e) => hook((FrameworkElement)sender, e)));
        return routed;
    }
}
