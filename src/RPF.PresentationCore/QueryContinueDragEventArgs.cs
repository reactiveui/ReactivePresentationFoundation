// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference declaration, resources, license and hashes accompany this change.
namespace System.Windows;

#nullable disable annotations

/// <summary>Contains state used to decide whether a drag operation should continue.</summary>
public sealed class QueryContinueDragEventArgs : RoutedEventArgs
{
    /// <summary>Stores whether the Escape key was pressed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private bool _escapePressed;

    /// <summary>Stores the active drag input flags.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private DragDropKeyStates _dragDropKeyStates;

    /// <summary>Stores the requested drag action.</summary>
    private DragAction _action;

    /// <summary>Initializes a new instance of the <see cref="QueryContinueDragEventArgs"/> class.</summary>
    /// <param name="escapePressed">Whether the Escape key was pressed.</param>
    /// <param name="dragDropKeyStates">The current keyboard and mouse-button state.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit internal constructor preserves genuine runtime behavior and metadata.")]
    internal QueryContinueDragEventArgs(bool escapePressed, DragDropKeyStates dragDropKeyStates)
    {
        const DragDropKeyStates AllKeyStates =
            DragDropKeyStates.LeftMouseButton |
            DragDropKeyStates.RightMouseButton |
            DragDropKeyStates.ShiftKey |
            DragDropKeyStates.ControlKey |
            DragDropKeyStates.MiddleMouseButton |
            DragDropKeyStates.AltKey;
        if (((int)dragDropKeyStates & ~(int)AllKeyStates) != 0)
        {
            System.Diagnostics.Debug.Fail("Invalid dragDropKeyStates");
        }

        _escapePressed = escapePressed;
        _dragDropKeyStates = dragDropKeyStates;
    }

    /// <summary>Gets a value indicating whether the Escape key was pressed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical accessor metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserve canonical backing-field and accessor metadata.")]
    public bool EscapePressed => _escapePressed;

    /// <summary>Gets the current keyboard and mouse-button state.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical accessor metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserve canonical backing-field and accessor metadata.")]
    public DragDropKeyStates KeyStates => _dragDropKeyStates;

    /// <summary>Gets or sets the requested drag action.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical accessor metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserve canonical backing-field and accessor metadata.")]
    public DragAction Action
    {
        get => _action;
        set
        {
            if (value is not (DragAction.Continue or DragAction.Drop or DragAction.Cancel))
            {
                throw new ArgumentException(QueryContinueDragEventArgsResources.Format(
                    QueryContinueDragEventArgsResources.DragDrop_DragActionInvalid,
                    nameof(value)));
            }

            _action = value;
        }
    }

    /// <summary>Invokes the canonical typed handler.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (QueryContinueDragEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
