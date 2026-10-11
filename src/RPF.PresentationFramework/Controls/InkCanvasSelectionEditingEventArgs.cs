// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
// Events.cs; retained source, license and hashes accompany this change.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the original and proposed rectangles for an ink-canvas selection edit.</summary>
public class InkCanvasSelectionEditingEventArgs : CancelEventArgs
{
    /// <summary>The selection rectangle before the edit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserves the canonical mutable runtime field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable runtime field metadata.")]
    private Rect _oldRectangle;

    /// <summary>The proposed selection rectangle after the edit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserves the canonical mutable runtime field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable runtime field metadata.")]
    private Rect _newRectangle;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasSelectionEditingEventArgs"/> class.</summary>
    /// <param name="oldRectangle">The selection rectangle before the edit.</param>
    /// <param name="newRectangle">The proposed selection rectangle after the edit.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical internal constructor and explicit field storage.")]
    internal InkCanvasSelectionEditingEventArgs(Rect oldRectangle, Rect newRectangle)
    {
        _oldRectangle = oldRectangle;
        _newRectangle = newRectangle;
    }

    /// <summary>Gets the selection rectangle before the edit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserves the canonical explicit getter metadata.")]
    public Rect OldRectangle => _oldRectangle;

    /// <summary>Gets or sets the proposed selection rectangle after the edit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserves the canonical explicit accessor metadata.")]
    public Rect NewRectangle
    {
        get => _newRectangle;
        set => _newRectangle = value;
    }
}

/// <summary>Handles an ink-canvas selection moving or resizing event.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The selection edit data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1402", Justification = "Preserves the canonical WPF event contract grouping.")]
public delegate void InkCanvasSelectionEditingEventHandler(object sender, InkCanvasSelectionEditingEventArgs e);

#nullable restore annotations
