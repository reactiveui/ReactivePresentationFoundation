// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides common state for data object copying, pasting, and setting data events.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "Preserve the canonical abstract base class API.")]
public abstract class DataObjectEventArgs : RoutedEventArgs
{
    /// <summary>Whether the operation belongs to a drag and drop operation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private bool _isDragDrop;

    /// <summary>Whether the command has been permanently cancelled.</summary>
    private bool _commandCancelled;

    /// <summary>Initializes a new instance of the <see cref="DataObjectEventArgs"/> class.</summary>
    /// <param name="routedEvent">The copying, pasting, or setting data event identifier.</param>
    /// <param name="isDragDrop">Whether this operation belongs to drag and drop.</param>
    /// <exception cref="ArgumentOutOfRangeException">The event identifier is not a supported data object event.</exception>
    internal DataObjectEventArgs(RoutedEvent routedEvent, bool isDragDrop)
    {
        if (routedEvent != DataObject.CopyingEvent && routedEvent != DataObject.PastingEvent && routedEvent != DataObject.SettingDataEvent)
        {
            throw new ArgumentOutOfRangeException(nameof(routedEvent));
        }

        RoutedEvent = routedEvent;
        _isDragDrop = isDragDrop;
        _commandCancelled = false;
    }

    /// <summary>Gets whether this operation belongs to drag and drop.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool IsDragDrop => _isDragDrop;

    /// <summary>Gets whether the command has been cancelled.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public bool CommandCancelled => _commandCancelled;

    /// <summary>Permanently cancels the associated command.</summary>
    public void CancelCommand() => _commandCancelled = true;
}
