// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for a drag event, which carries the dragged data and the effects a target may apply.</summary>
public sealed class DragEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DragEventArgs"/> class for a drag operation.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held during the drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    internal DragEventArgs(IDataObject data, DragDropKeyStates keyStates, DragDropEffects allowedEffects)
    {
        Data = data;
        KeyStates = keyStates;
        AllowedEffects = allowedEffects;
    }

    /// <summary>Gets the effects the drag source allows.</summary>
    public DragDropEffects AllowedEffects { get; }

    /// <summary>Gets the dragged data.</summary>
    public IDataObject Data { get; }

    /// <summary>Gets or sets the effect the target applies to the drag.</summary>
    public DragDropEffects Effects { get; set; }

    /// <summary>Gets the keys and buttons held during the drag.</summary>
    public DragDropKeyStates KeyStates { get; }

    /// <summary>Gets the position of the pointer relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    public Point GetPosition(IInputElement relativeTo) => Mouse.GetPosition(relativeTo);

    /// <summary>Invokes a drag handler with this event data.</summary>
    /// <param name="genericHandler">The drag handler to invoke.</param>
    /// <param name="genericTarget">The object that raised the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
        ((DragEventHandler)genericHandler)(genericTarget, this);
}

/// <summary>Represents the method that handles a drag event.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF DragEventHandler delegate name.")]
public delegate void DragEventHandler(object sender, DragEventArgs e);

#nullable restore annotations
