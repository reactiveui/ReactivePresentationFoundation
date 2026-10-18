// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference declaration, license and hashes accompany this change.
namespace System.Windows;

#nullable disable annotations

/// <summary>Contains feedback state for a drag-and-drop routed event.</summary>
public sealed class GiveFeedbackEventArgs : RoutedEventArgs
{
    /// <summary>Stores the drag-and-drop effect reported to the feedback handler.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private DragDropEffects _effects;

    /// <summary>Stores whether the handler requests the default cursors.</summary>
    private bool _useDefaultCursors;

    /// <summary>Initializes a new instance of the <see cref="GiveFeedbackEventArgs"/> class.</summary>
    /// <param name="effects">The effect of the drag operation.</param>
    /// <param name="useDefaultCursors">Whether to use the default cursors.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Roslynator",
        "RCS1258",
        Justification = "The inlined mask preserves the genuine DragDrop validation set without introducing the absent DragDrop service.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST2495",
        Justification = "The inlined mask preserves the genuine DragDrop validation set without introducing the absent DragDrop service.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit internal constructor preserves the genuine runtime behavior and metadata.")]
    internal GiveFeedbackEventArgs(DragDropEffects effects, bool useDefaultCursors)
    {
        if (((int)effects & ~(int)(DragDropEffects.None |
            DragDropEffects.Copy |
            DragDropEffects.Move |
            DragDropEffects.Link |
            DragDropEffects.Scroll |
            DragDropEffects.All)) != 0)
        {
            System.Diagnostics.Debug.Fail("Invalid effects");
        }

        _effects = effects;
        _useDefaultCursors = useDefaultCursors;
    }

    /// <summary>Gets the effect of the drag operation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical accessor metadata.")]
    public DragDropEffects Effects => _effects;

    /// <summary>Gets or sets whether the handler requests the default cursors.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical accessor metadata.")]
    public bool UseDefaultCursors
    {
        get => _useDefaultCursors;
        set => _useDefaultCursors = value;
    }

    /// <summary>Invokes the canonical typed handler.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (GiveFeedbackEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
