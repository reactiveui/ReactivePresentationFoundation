// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SelectorCompositionSample;

/// <summary>Owns shared data selection and independent binding projections for one workspace.</summary>
public sealed class SelectionWorkspaceModel : INotifyPropertyChanged
{
    /// <summary>Notifies each view when its shared selection or projection changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets data shared by all three selector views in this workspace.</summary>
    public ObservableCollection<SelectionEntry> Entries { get; } = [];

    /// <summary>Gets or sets the data object selected by all three views.</summary>
    public SelectionEntry? SelectedItem { get; set => Set(ref field, value); }

    /// <summary>Gets or sets the list's independent two-way selected-index projection.</summary>
    public int ListIndex { get; set => Set(ref field, value); } = -1;

    /// <summary>Gets or sets the combo's independent two-way selected-index projection.</summary>
    public int ComboIndex { get; set => Set(ref field, value); } = -1;

    /// <summary>Gets or sets the tab control's independent two-way selected-index projection.</summary>
    public int TabIndex { get; set => Set(ref field, value); } = -1;

    /// <summary>Gets or sets the list's independent two-way selected-value projection.</summary>
    public object? ListValue { get; set => Set(ref field, value); }

    /// <summary>Gets or sets the combo's independent two-way selected-value projection.</summary>
    public object? ComboValue { get; set => Set(ref field, value); }

    /// <summary>Gets or sets the tab control's independent two-way selected-value projection.</summary>
    public object? TabValue { get; set => Set(ref field, value); }

    /// <summary>Replaces a bound value only when its value changes.</summary>
    /// <typeparam name="T">The property's type.</typeparam>
    /// <param name="field">The current value.</param>
    /// <param name="value">The replacement.</param>
    /// <param name="name">The notifying property.</param>
    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new(name));
    }
}
