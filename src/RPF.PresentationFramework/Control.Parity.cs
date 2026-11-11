// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Scrolling hooks for <see cref="Control"/>.</summary>
public partial class Control
{
    /// <summary>Identifies the tunneling double-click event.</summary>
    public static readonly RoutedEvent PreviewMouseDoubleClickEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewMouseDoubleClick),
        RoutingStrategy.Direct,
        typeof(MouseButtonEventHandler),
        typeof(Control));

    /// <summary>Identifies the double-click event.</summary>
    public static readonly RoutedEvent MouseDoubleClickEvent = EventManager.RegisterRoutedEvent(
        nameof(MouseDoubleClick),
        RoutingStrategy.Direct,
        typeof(MouseButtonEventHandler),
        typeof(Control));

    /// <summary>The click count that raises double-click events.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>Occurs before a mouse button is double-clicked on this control.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the public WPF event signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the public WPF event signature.")]
    public event MouseButtonEventHandler PreviewMouseDoubleClick
    {
        add => AddHandler(PreviewMouseDoubleClickEvent, value);
        remove => RemoveHandler(PreviewMouseDoubleClickEvent, value);
    }

    /// <summary>Occurs when a mouse button is double-clicked on this control.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the public WPF event signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the public WPF event signature.")]
    public event MouseButtonEventHandler MouseDoubleClick
    {
        add => AddHandler(MouseDoubleClickEvent, value);
        remove => RemoveHandler(MouseDoubleClickEvent, value);
    }

    /// <summary>Gets a value indicating whether the control handles keyboard scrolling itself.</summary>
    protected internal virtual bool HandlesScrolling => false;

    /// <summary>Raises the preview double-click event.</summary>
    /// <param name="e">The mouse button data.</param>
    protected virtual void OnPreviewMouseDoubleClick(MouseButtonEventArgs e)
    {
        // Raised through the routed event; subclasses may observe it here.
    }

    /// <summary>Raises the double-click event.</summary>
    /// <param name="e">The mouse button data.</param>
    protected virtual void OnMouseDoubleClick(MouseButtonEventArgs e)
    {
        // Raised through the routed event; subclasses may observe it here.
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (e.ClickCount != DoubleClickCount)
        {
            return;
        }

        OnPreviewMouseDoubleClick(RaiseDoubleClick(e, PreviewMouseDoubleClickEvent));
    }

    /// <inheritdoc/>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.ClickCount != DoubleClickCount)
        {
            return;
        }

        OnMouseDoubleClick(RaiseDoubleClick(e, MouseDoubleClickEvent));
    }

    /// <summary>Raises a double-click routed event derived from a mouse-down event.</summary>
    /// <param name="e">The originating mouse-down data.</param>
    /// <param name="routedEvent">The double-click event to raise.</param>
    /// <returns>The data that was raised.</returns>
    private MouseButtonEventArgs RaiseDoubleClick(MouseButtonEventArgs e, RoutedEvent routedEvent)
    {
        var args = new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, e.ChangedButton) { RoutedEvent = routedEvent, Source = this, ClickCount = DoubleClickCount };
        RaiseEvent(args);
        return args;
    }
}
