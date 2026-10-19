// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace AdvancedUserControlLab;

/// <summary>Supplies two independently notifying name values.</summary>
public sealed class PersonName : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the first name.</summary>
    public string FirstName
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new(nameof(FirstName)));
        }
    } = string.Empty;

    /// <summary>Gets or sets the last name.</summary>
    public string LastName
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new(nameof(LastName)));
        }
    } = string.Empty;
}
