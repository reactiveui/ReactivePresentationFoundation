// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Describes the presentation of a collection view group.</summary>
public partial class GroupStyle : INotifyPropertyChanged
{
    /// <summary>Occurs when a presentation property changes.</summary>
    [SuppressMessage("Design", "CA1070", Justification = "The canonical WPF contract exposes a protected virtual PropertyChanged event.")]
    [SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract uses PropertyChangedEventHandler for property notifications.")]
    [SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract uses PropertyChangedEventHandler for property notifications.")]
    protected virtual event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    /// <summary>Gets the default group presentation.</summary>
    public static GroupStyle Default { get; } = new();

    /// <summary>Gets or sets the template used for a group header.</summary>
    [DefaultValue(null)]
    public DataTemplate? HeaderTemplate
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(HeaderTemplate)));
        }
    }

    /// <summary>Gets or sets the selector used when no explicit header template is supplied.</summary>
    [DefaultValue(null)]
    public DataTemplateSelector? HeaderTemplateSelector
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(HeaderTemplateSelector)));
        }
    }

    /// <summary>Gets or sets the composite format used for a textual header.</summary>
    [DefaultValue(null)]
    public string? HeaderStringFormat
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(HeaderStringFormat)));
        }
    }

    /// <summary>Gets or sets the style applied to generated group containers.</summary>
    [DefaultValue(null)]
    public Style? ContainerStyle
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(ContainerStyle)));
        }
    }

    /// <summary>Gets or sets the selector used when no explicit container style is supplied.</summary>
    [DefaultValue(null)]
    public StyleSelector? ContainerStyleSelector
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(ContainerStyleSelector)));
        }
    }

    /// <summary>Gets or sets whether groups with no leaf items are hidden.</summary>
    [DefaultValue(false)]
    public bool HidesIfEmpty
    {
        get => field;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(HidesIfEmpty)));
        }
    }

    /// <summary>Raises the presentation property notification.</summary>
    /// <param name="e">The changed property.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => PropertyChanged?.Invoke(this, e);
}
