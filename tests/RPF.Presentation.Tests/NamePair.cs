// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>A data item with a first and a last name, as the sources of a MultiBinding are.</summary>
internal sealed class NamePair : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the first name.</summary>
    public string First
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(First)));
        }
    }

    = string.Empty;

    /// <summary>Gets or sets the last name.</summary>
    public string Last
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Last)));
        }
    }

    = string.Empty;
}
