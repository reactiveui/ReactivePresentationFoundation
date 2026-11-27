// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>Collects the categories of one jump list and hands them to the dock menu when the list is committed.</summary>
/// <param name="owner">The backend that began the list.</param>
internal sealed class MacJumpListSession(MacJumpListBackend owner) : IJumpListSession
{
    /// <summary>The categories as they were added, with the items the dock menu took.</summary>
    private readonly List<(string? Name, IReadOnlyList<JumpItem> Items)> _categories = [];

    /// <inheritdoc/>
    public IReadOnlyList<JumpItem?> RemovedItems => [];

    /// <inheritdoc/>
    public void AppendKnownCategories(bool frequent, bool recent)
    {
        // The dock menu keeps no frequent or recent category of its own; AppKit lists the recent documents the application recorded.
    }

    /// <inheritdoc/>
    public void AddCategory(string? category, IReadOnlyList<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons)
    {
        var isTasks = string.IsNullOrEmpty(category);
        List<JumpItem> accepted = [with(items.Count)];
        foreach (var item in items)
        {
            if (MacDockMenuPlan.Accepts(item, isTasks, MacDockMenuBuilder.HasHandler, out var reason))
            {
                accepted.Add(item);
                continue;
            }

            rejected.Add(item);
            reasons.Add(reason);
        }

        _categories.Add((isTasks ? null : category, accepted));
    }

    /// <inheritdoc/>
    public void Commit() => owner.Publish(MacDockMenuPlan.Build(JumpCategoryOrder.Arrange(_categories)));

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}
