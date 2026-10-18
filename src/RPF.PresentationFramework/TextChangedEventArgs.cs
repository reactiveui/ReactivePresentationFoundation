// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Contains the undo action and changes associated with editable text changes.</summary>
public class TextChangedEventArgs : RoutedEventArgs
{
    /// <summary>The effect of the change on the undo stack.</summary>
    private readonly UndoAction _undoAction;

    /// <summary>The collection supplied when the event arguments were created.</summary>
    private readonly ICollection<TextChange> _changes;

    /// <summary>Initializes a new instance of the <see cref="TextChangedEventArgs"/> class.</summary>
    /// <param name="id">The routed event identifier.</param>
    /// <param name="action">The effect on the undo stack.</param>
    /// <param name="changes">The collection of text changes, retained without copying.</param>
    public TextChangedEventArgs(RoutedEvent id, UndoAction action, ICollection<TextChange> changes)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (action is < UndoAction.None or > UndoAction.Create)
        {
            throw new InvalidEnumArgumentException(nameof(action), (int)action, typeof(UndoAction));
        }

        RoutedEvent = id;
        _undoAction = action;
        _changes = changes;
    }

    /// <summary>Initializes a new instance of the <see cref="TextChangedEventArgs"/> class with no changes.</summary>
    /// <param name="id">The routed event identifier.</param>
    /// <param name="action">The effect on the undo stack.</param>
    public TextChangedEventArgs(RoutedEvent id, UndoAction action)
        : this(id, action, ReadOnlyCollection<TextChange>.Empty)
    {
    }

    /// <summary>Gets the effect of this change on the undo stack.</summary>
    public UndoAction UndoAction => _undoAction;

    /// <summary>Gets the collection supplied when the event arguments were created.</summary>
    public ICollection<TextChange> Changes => _changes;

    /// <summary>Invokes the strongly typed text change handler.</summary>
    /// <param name="genericHandler">The text change handler.</param>
    /// <param name="genericTarget">The handler target.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (TextChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
