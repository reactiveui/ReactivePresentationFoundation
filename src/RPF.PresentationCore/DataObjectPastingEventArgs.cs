// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for the clipboard pasting event.</summary>
public sealed class DataObjectPastingEventArgs : DataObjectEventArgs
{
    /// <summary>The original clipboard data object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the original clipboard data object.")]
    private readonly IDataObject _originalDataObject;

    /// <summary>The data object selected for pasting.</summary>
    private IDataObject _dataObject;

    /// <summary>The selected clipboard format.</summary>
    private string _formatToApply;

    /// <summary>Initializes a new instance of the <see cref="DataObjectPastingEventArgs"/> class.</summary>
    /// <param name="dataObject">The data object to paste.</param>
    /// <param name="isDragDrop">Whether the operation is part of drag and drop.</param>
    /// <param name="formatToApply">The initially selected format.</param>
    public DataObjectPastingEventArgs(IDataObject dataObject, bool isDragDrop, string formatToApply)
        : base(System.Windows.DataObject.PastingEvent, isDragDrop)
    {
        ArgumentNullException.ThrowIfNull(dataObject);
        ArgumentNullException.ThrowIfNull(formatToApply);
        if (formatToApply.Length == 0)
        {
            throw new ArgumentException("Empty string is not a valid value for parameter 'format'.");
        }

        if (!dataObject.GetDataPresent(formatToApply))
        {
            throw new ArgumentException($"'{formatToApply}' data format is not present on DataObject.");
        }

        _originalDataObject = dataObject;
        _dataObject = dataObject;
        _formatToApply = formatToApply;
    }

    /// <summary>Gets the original clipboard data object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical accessor metadata.")]
    public IDataObject SourceDataObject => _originalDataObject;

    /// <summary>Gets or sets the data object selected for pasting.</summary>
    public IDataObject DataObject
    {
        get => _dataObject;

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            string[] availableFormats = value.GetFormats(autoConvert: false);
            if (availableFormats is null || availableFormats.Length == 0)
            {
                throw new ArgumentException("Data object must have at least one format.");
            }

            _dataObject = value;
            _formatToApply = availableFormats[0];
        }
    }

    /// <summary>Gets or sets the format selected for pasting.</summary>
    public string FormatToApply
    {
        get => _formatToApply;

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!_dataObject.GetDataPresent(value))
            {
                throw new ArgumentException($"'{value}' data format is not present on DataObject.");
            }

            _formatToApply = value;
        }
    }

    /// <summary>Invokes the type specific pasting event handler.</summary>
    /// <param name="genericHandler">The delegate to invoke.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DataObjectPastingEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
