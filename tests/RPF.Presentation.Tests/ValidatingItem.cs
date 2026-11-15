// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>A data item that can refuse a name in each way a source can: by throwing, by reporting a data error, and by notifying errors.</summary>
internal sealed class ValidatingItem : INotifyPropertyChanged, IDataErrorInfo, INotifyDataErrorInfo
{
    /// <summary>The name the item throws for.</summary>
    internal const string Throws = "throws";

    /// <summary>The name the item reports a data error for.</summary>
    internal const string Reports = "reports";

    /// <summary>The name the item notifies an error for.</summary>
    internal const string Notifies = "notifies";

    /// <summary>The error the item reports for <see cref="Reports"/>.</summary>
    internal const string DataError = "data error";

    /// <summary>The error the item notifies for <see cref="Notifies"/>.</summary>
    internal const string NotifiedError = "notified error";

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>Gets or sets the name, which the item throws for, reports an error for, or notifies an error for, by its value.</summary>
    public string Name
    {
        get;
        set
        {
            if (value == Throws)
            {
                throw new InvalidOperationException(Throws);
            }

            field = value;
            Writes++;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
            HasErrors = value == Notifies;
            ErrorsChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    = string.Empty;

    /// <summary>Gets the number of times the name was written.</summary>
    public int Writes { get; private set; }

    /// <inheritdoc/>
    public string Error => string.Empty;

    /// <inheritdoc/>
    public bool HasErrors { get; private set; }

    /// <inheritdoc/>
    public string this[string columnName] => columnName == nameof(Name) && Name == Reports ? DataError : string.Empty;

    /// <inheritdoc/>
    public IEnumerable GetErrors(string? propertyName) => HasErrors && propertyName == nameof(Name) ? new[] { NotifiedError } : Array.Empty<string>();
}
