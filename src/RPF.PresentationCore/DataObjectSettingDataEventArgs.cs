// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for the <see cref="DataObject.SettingDataEvent"/> event.</summary>
public sealed class DataObjectSettingDataEventArgs : DataObjectEventArgs
{
    /// <summary>The data object receiving the format.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private IDataObject _dataObject;

    /// <summary>The format being added.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves canonical mutable field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves canonical mutable field metadata.")]
    private string _format;

    /// <summary>Initializes a new instance of the <see cref="DataObjectSettingDataEventArgs"/> class.</summary>
    /// <param name="dataObject">The data object receiving the format.</param>
    /// <param name="format">The format being added.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical construction and explicit getter metadata.")]
    public DataObjectSettingDataEventArgs(IDataObject dataObject, string format)
        : base(System.Windows.DataObject.SettingDataEvent, isDragDrop: false)
    {
        ArgumentNullException.ThrowIfNull(dataObject);
        ArgumentNullException.ThrowIfNull(format);
        _dataObject = dataObject;
        _format = format;
    }

    /// <summary>Gets the data object receiving the format.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public IDataObject DataObject => _dataObject;

    /// <summary>Gets the format being added.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public string Format => _format;

    /// <summary>Invokes the type-specific event handler.</summary>
    /// <param name="genericHandler">The delegate to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        DataObjectSettingDataEventHandler handler = (DataObjectSettingDataEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
