// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CollectionViewWorkspaceSample;

/// <summary>Represents one mutable row projected through a collection view.</summary>
public sealed class WorkItem : INotifyPropertyChanged
{
    /// <summary>Initializes a new instance of the <see cref="WorkItem"/> class.</summary>
    /// <param name="id">The stable identity.</param>
    /// <param name="title">The visible title.</param>
    /// <param name="owner">The responsible owner.</param>
    /// <param name="priority">The sortable priority.</param>
    /// <param name="tags">The group memberships demonstrated by the grouping workspace.</param>
    public WorkItem(int id, string title, string owner, int priority, params string[] tags)
    {
        Id = id;
        Title = title;
        Owner = owner;
        Priority = priority;
        Tags = tags;
    }

    /// <summary>Notifies bindings when mutable row values change.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the stable identity.</summary>
    public int Id { get; }

    /// <summary>Gets or sets the visible title.</summary>
    public string Title { get; set => Set(ref field, value); }

    /// <summary>Gets or sets the responsible owner.</summary>
    public string Owner { get; set => Set(ref field, value); }

    /// <summary>Gets or sets the sortable priority.</summary>
    public int Priority { get; set => Set(ref field, value); }

    /// <summary>Gets the group memberships demonstrated by the grouping workspace.</summary>
    public string[] Tags { get; }

    /// <summary>Returns the display text used by default item presentation.</summary>
    /// <returns>The visible row label.</returns>
    public override string ToString() => $"{Title} (P{Priority}, {Owner})";

    /// <summary>Commits a changed property and publishes its name.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="storage">The current value.</param>
    /// <param name="value">The proposed value.</param>
    /// <param name="propertyName">The caller's property name.</param>
    private void Set<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new(propertyName));
    }
}
