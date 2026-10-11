// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Linux;

/// <summary>The items of a quicklist menu, with the revision that tells the launcher when they changed.</summary>
internal sealed class DbusMenuModel
{
    /// <summary>The model of a menu with no items.</summary>
    internal static readonly DbusMenuModel Empty = new(0, []);

    /// <summary>Initializes a new instance of the <see cref="DbusMenuModel"/> class.</summary>
    /// <param name="revision">The revision of the layout.</param>
    /// <param name="entries">The items below the root, in order.</param>
    internal DbusMenuModel(uint revision, IReadOnlyList<DbusMenuEntry> entries)
    {
        Revision = revision;
        Entries = entries;
    }

    /// <summary>Gets the revision of the layout.</summary>
    internal uint Revision { get; }

    /// <summary>Gets the items below the root.</summary>
    internal IReadOnlyList<DbusMenuEntry> Entries { get; }

    /// <summary>Builds the menu of a jump list: each custom category is a disabled heading with its items, then the tasks of the tasks category.</summary>
    /// <param name="revision">The revision of the layout.</param>
    /// <param name="categories">The categories in the order they are shown, with the name of each, or null or empty for the tasks category.</param>
    /// <param name="activate">Runs an item when the user chooses it.</param>
    /// <returns>The menu.</returns>
    internal static DbusMenuModel FromCategories(uint revision, IReadOnlyList<(string? Name, IReadOnlyList<JumpItem> Items)> categories, Action<JumpItem> activate)
    {
        var entries = new List<DbusMenuEntry>();
        foreach (var (name, items) in categories)
        {
            if (items.Count == 0)
            {
                continue;
            }

            if (entries.Count > 0)
            {
                entries.Add(new(entries.Count + 1, string.Empty, true, false, null));
            }

            if (!string.IsNullOrEmpty(name))
            {
                entries.Add(new(entries.Count + 1, name, false, false, null));
            }

            foreach (var item in items)
            {
                entries.Add(EntryOf(entries.Count + 1, item, activate));
            }
        }

        return new(revision, entries);
    }

    /// <summary>Finds an item.</summary>
    /// <param name="id">The identifier of the item.</param>
    /// <returns>The item, or null when there is none.</returns>
    internal DbusMenuEntry? Find(int id)
    {
        foreach (var entry in Entries)
        {
            if (entry.Id == id)
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>Builds the item of a jump item.</summary>
    /// <param name="id">The identifier of the item.</param>
    /// <param name="item">The jump item.</param>
    /// <param name="activate">Runs the jump item.</param>
    /// <returns>The menu item; a task without a title is a separator.</returns>
    private static DbusMenuEntry EntryOf(int id, JumpItem item, Action<JumpItem> activate)
    {
        return item is JumpTask { Title: null or "" }
            ? new(id, string.Empty, true, false, null)
            : new(id, LabelOf(item), false, true, () => activate(item));
    }

    /// <summary>Gets the text of the menu item for a jump item: the title of a task, or the name of the file or folder of a path.</summary>
    /// <param name="item">The jump item.</param>
    /// <returns>The label.</returns>
    private static string LabelOf(JumpItem item)
    {
        if (item is JumpTask task)
        {
            return task.Title!;
        }

        var path = ((JumpPath)item).Path;
        var name = Path.GetFileName(path);
        return name.Length > 0 ? name : path;
    }
}
