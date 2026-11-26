// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Raises the drag events on the elements of a window for a drag that comes from the operating system, which is the drop target of the window.</summary>
public sealed class NativeDropTarget
{
    /// <summary>The root visual of the window.</summary>
    private readonly Visual _root;

    /// <summary>Raises the events and follows the element under the drag.</summary>
    private readonly DragDropTarget _target = new();

    /// <summary>Initializes a new instance of the <see cref="NativeDropTarget"/> class.</summary>
    /// <param name="root">The root visual of the window.</param>
    public NativeDropTarget(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _root = root;
    }

    /// <summary>Initializes a new instance of the <see cref="NativeDropTarget"/> class with a native hover feedback ownership check.</summary>
    /// <param name="root">The root visual of the window.</param>
    /// <param name="ownsFeedback">Whether this native session may update built-in hover feedback.</param>
    /// <remarks>This RPF host extension leaves routed events and committed Drop effects unchanged.</remarks>
    public NativeDropTarget(Visual root, Func<bool> ownsFeedback)
        : this(root)
    {
        ArgumentNullException.ThrowIfNull(ownsFeedback);
        _target.CanUpdateNativeFeedback = ownsFeedback;
    }

    /// <summary>Starts a drag over the window.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="point">The pointer position in the coordinates of the window.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect the element under the pointer applies, which is none when no element accepts drops there.</returns>
    public DragDropEffects DragEnter(IDataObject data, DragDropKeyStates keyStates, Point point, DragDropEffects allowedEffects)
    {
        ArgumentNullException.ThrowIfNull(data);
        var effects = allowedEffects;
        _ = _target.Enter(data, keyStates, _root, point, ref effects);
        return effects;
    }

    /// <summary>Moves the drag over the window.</summary>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="point">The pointer position in the coordinates of the window.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect the element under the pointer applies.</returns>
    public DragDropEffects DragOver(DragDropKeyStates keyStates, Point point, DragDropEffects allowedEffects)
    {
        var effects = allowedEffects;
        _target.Over(keyStates, _root, point, ref effects);
        return effects;
    }

    /// <summary>Ends the drag over the window without a drop.</summary>
    public void DragLeave() => _target.Leave();

    /// <summary>Clears native hover state and built-in feedback without raising routed input.</summary>
    /// <remarks>This RPF host extension is used when a native owner stops accepting input.</remarks>
    public void Retire() => _target.Retire();

    /// <summary>Clears a retired hover while preserving feedback owned by a newer native session.</summary>
    /// <param name="preserve">A newer native hover whose built-in feedback must remain intact.</param>
    /// <remarks>This RPF host extension does not raise routed input.</remarks>
    public void Retire(NativeDropTarget? preserve) => _target.Retire(preserve?._target);

    /// <summary>Drops the data on the element under the pointer.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys and buttons held down.</param>
    /// <param name="point">The pointer position in the coordinates of the window.</param>
    /// <param name="effects">The effect of the last drag-over event.</param>
    /// <returns>The effect the element applied.</returns>
    public DragDropEffects Drop(IDataObject data, DragDropKeyStates keyStates, Point point, DragDropEffects effects)
    {
        ArgumentNullException.ThrowIfNull(data);
        _target.Drop(data, keyStates, _root, point, ref effects);
        return effects;
    }
}
