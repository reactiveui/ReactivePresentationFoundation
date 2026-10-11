// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Presentation;

/// <summary>Receives one jump list while it is built; disposing it without calling <see cref="Commit"/> discards the list. This interface is an RPF addition to WPF.</summary>
public interface IJumpListSession : IDisposable
{
    /// <summary>Gets the items that the user removed since the list was last committed. An entry is null when the platform could not turn a removed item into a jump item.</summary>
    IReadOnlyList<JumpItem?> RemovedItems { get; }

    /// <summary>Adds the categories that the platform fills itself.</summary>
    /// <param name="frequent">Whether the frequent category is shown.</param>
    /// <param name="recent">Whether the recent category is shown.</param>
    void AppendKnownCategories(bool frequent, bool recent);

    /// <summary>Adds a category of items. Items are in the order the user sees them.</summary>
    /// <param name="category">The title of the category, or null or empty for the tasks category.</param>
    /// <param name="items">The paths and tasks of the category.</param>
    /// <param name="rejected">Receives the items the platform did not accept.</param>
    /// <param name="reasons">Receives the reason for each entry of <paramref name="rejected"/>.</param>
    void AddCategory(string? category, IReadOnlyList<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons);

    /// <summary>Publishes the list.</summary>
    void Commit();
}
