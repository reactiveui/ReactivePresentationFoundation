// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform;

/// <summary>Puts the categories of a jump list in the order a menu shows them.</summary>
internal static class JumpCategoryOrder
{
    /// <summary>Orders the categories as they were added by <see cref="JumpList"/>, which adds the custom categories last first and the tasks category after them.</summary>
    /// <param name="added">The categories in the order they were added; a null or empty name is the tasks category.</param>
    /// <returns>The custom categories in the order they were declared, then the tasks.</returns>
    internal static List<(string? Name, IReadOnlyList<JumpItem> Items)> Arrange(IReadOnlyList<(string? Name, IReadOnlyList<JumpItem> Items)> added)
    {
        var ordered = new List<(string? Name, IReadOnlyList<JumpItem> Items)>(added.Count);
        for (var i = added.Count - 1; i >= 0; i--)
        {
            if (added[i].Name is not null)
            {
                ordered.Add(added[i]);
            }
        }

        foreach (var category in added)
        {
            if (category.Name is null)
            {
                ordered.Add(category);
            }
        }

        return ordered;
    }
}
