// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for the <see cref="DataObject.CopyingEvent"/> event.</summary>
public sealed class DataObjectCopyingEventArgs : DataObjectEventArgs
{
    /// <summary>Stores the data object prepared for copying or dragging.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    private IDataObject _dataObject;

    /// <summary>Initializes a new instance of the <see cref="DataObjectCopyingEventArgs"/> class.</summary>
    /// <param name="dataObject">The data object prepared for copying or dragging.</param>
    /// <param name="isDragDrop">Whether the operation is part of a drag-and-drop operation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dataObject"/> is null.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical construction and explicit getter metadata.")]
    public DataObjectCopyingEventArgs(IDataObject dataObject, bool isDragDrop)
        : base(System.Windows.DataObject.CopyingEvent, isDragDrop)
    {
        ArgumentNullException.ThrowIfNull(dataObject);
        _dataObject = dataObject;
    }

    /// <summary>Gets the data object prepared for copying or dragging.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public IDataObject DataObject => _dataObject;

    /// <summary>Invokes the type-specific copying handler.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DataObjectCopyingEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
