// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for a drag event, which carries the dragged data and the effects a target may apply.</summary>
public sealed class DragEventArgs : RoutedEventArgs
{
    /// <summary>The element that receives the drag, or null when the position is not relative to a target.</summary>
    private readonly DependencyObject _target;

    /// <summary>The position of the pointer in the coordinate space of the target.</summary>
    private readonly Point _dropPoint;

    /// <summary>The effect the target applies to the drag.</summary>
    private DragDropEffects _effects;

    /// <summary>Initializes a new instance of the <see cref="DragEventArgs"/> class for a drag operation without a target.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held during the drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    internal DragEventArgs(IDataObject data, DragDropKeyStates keyStates, DragDropEffects allowedEffects)
        : this(data, keyStates, allowedEffects, null, default)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DragEventArgs"/> class for a drag operation over a target.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held during the drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <param name="target">The element that receives the drag.</param>
    /// <param name="point">The position of the pointer in the coordinate space of the target.</param>
    internal DragEventArgs(IDataObject data, DragDropKeyStates keyStates, DragDropEffects allowedEffects, DependencyObject target, Point point)
    {
        Data = data;
        KeyStates = keyStates;
        AllowedEffects = allowedEffects;
        _target = target;
        _dropPoint = point;
        _effects = allowedEffects;
    }

    /// <summary>Gets the effects the drag source allows.</summary>
    public DragDropEffects AllowedEffects { get; }

    /// <summary>Gets the dragged data.</summary>
    public IDataObject Data { get; }

    /// <summary>Gets or sets the effect the target applies to the drag.</summary>
    public DragDropEffects Effects
    {
        get => _effects;
        set => _effects = DragDrop.IsValidDragDropEffects(value)
            ? value
            : throw new ArgumentException(DragDrop.EffectsInvalidMessage);
    }

    /// <summary>Gets the keys and buttons held during the drag.</summary>
    public DragDropKeyStates KeyStates { get; }

    /// <summary>Gets or sets the native hover's current feedback ownership check.</summary>
    internal Func<bool> CanUpdateNativeFeedback { get; set; }

    /// <summary>Gets whether built-in hover feedback still belongs to this native callback.</summary>
    internal bool OwnsNativeFeedback => CanUpdateNativeFeedback?.Invoke() ?? true;

    /// <summary>Gets the position of the pointer relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    public Point GetPosition(IInputElement relativeTo)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        return _target is null ? Mouse.GetPosition(relativeTo) : DragDrop.TranslatePoint(_dropPoint, _target, relativeTo);
    }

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
