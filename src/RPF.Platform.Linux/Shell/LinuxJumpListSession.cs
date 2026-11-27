// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>Collects the categories of one jump list and publishes them as the quicklist when the list is committed.</summary>
/// <param name="owner">The backend that began the list.</param>
internal sealed class LinuxJumpListSession(LinuxJumpListBackend owner) : IJumpListSession
{
    /// <summary>The categories as they were added.</summary>
    private readonly List<(string? Name, IReadOnlyList<JumpItem> Items)> _categories = [];

    /// <inheritdoc/>
    public IReadOnlyList<JumpItem?> RemovedItems => [];

    /// <inheritdoc/>
    public void AppendKnownCategories(bool frequent, bool recent)
    {
        // The launcher keeps no frequent or recent category of its own; recent files go to the recently used list.
    }

    /// <inheritdoc/>
    public void AddCategory(string? category, IReadOnlyList<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons) =>
        _categories.Add((string.IsNullOrEmpty(category) ? null : category, [.. items]));

    /// <inheritdoc/>
    public void Commit()
    {
        // Categories arrive last first with the tasks last. The menu lists them in the order they were declared, with the tasks at the bottom.
        var ordered = new List<(string? Name, IReadOnlyList<JumpItem> Items)>(_categories.Count);
        for (var i = _categories.Count - 1; i >= 0; i--)
        {
            if (_categories[i].Name is not null)
            {
                ordered.Add(_categories[i]);
            }
        }

        foreach (var category in _categories)
        {
            if (category.Name is null)
            {
                ordered.Add(category);
            }
        }

        owner.Publish(ordered);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}
