// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>A data item that knows whether it is selected, as a view model behind an items control does.</summary>
internal sealed class SelectableItem : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets a value indicating whether the item is selected.</summary>
    public bool IsSelected
    {
        get;
        set
        {
            field = value;
            Writes++;
            PropertyChanged?.Invoke(this, new(nameof(IsSelected)));
        }
    }

    /// <summary>Gets or sets the name of the item.</summary>
    public string Name
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    = string.Empty;

    /// <summary>Gets the number of times the selection was written.</summary>
    public int Writes { get; private set; }
}
