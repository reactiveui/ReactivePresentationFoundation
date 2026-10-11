// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>Decides which jump items the dock menu takes and how the categories of a jump list become the rows of the menu. Nothing here calls into the system.</summary>
internal static class MacDockMenuPlan
{
    /// <summary>Decides whether the dock menu can show an item of a category.</summary>
    /// <param name="item">The item.</param>
    /// <param name="isTasksCategory">Whether the item is in the tasks category, where a task without a title is a separator.</param>
    /// <param name="hasHandler">Tells whether the system has an application that opens a path.</param>
    /// <param name="reason">Receives why the item is not taken.</param>
    /// <returns>
    /// Whether the item is taken. A path needs an application that opens it, else it is <see cref="JumpItemRejectionReason.NoRegisteredHandler"/>.
    /// A task needs a title unless it is a separator of the tasks category. Any other kind of item is <see cref="JumpItemRejectionReason.InvalidItem"/>.
    /// </returns>
    internal static bool Accepts(JumpItem item, bool isTasksCategory, Func<string, bool> hasHandler, out JumpItemRejectionReason reason)
    {
        reason = JumpItemRejectionReason.None;
        if (item is JumpTask task)
        {
            return AcceptsTask(task, isTasksCategory, out reason);
        }

        if (item is not JumpPath path)
        {
            reason = JumpItemRejectionReason.InvalidItem;
            return false;
        }

        if (hasHandler(path.Path))
        {
            return true;
        }

        reason = JumpItemRejectionReason.NoRegisteredHandler;
        return false;
    }

    /// <summary>Gets the text of the menu row of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The title of a task, or the name of the file or folder of a path, which is the whole path when it has no name.</returns>
    internal static string TitleOf(JumpItem item)
    {
        if (item is JumpTask task)
        {
            return task.Title ?? string.Empty;
        }

        var path = (item as JumpPath)?.Path ?? string.Empty;
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name.Length > 0 ? name : path;
    }

    /// <summary>Builds the rows of the dock menu.</summary>
    /// <param name="categories">The accepted items of each category in the order they are shown; a null or empty name is the tasks category.</param>
    /// <returns>
    /// The rows. A custom category is a disabled heading with its items below it, so every item is one click away (a submenu needs the pointer to rest on it).
    /// Groups are divided by lines and the tasks come last. Categories without items add nothing, and a task without a title is a line.
    /// </returns>
    internal static List<MacDockMenuEntry> Build(IReadOnlyList<(string? Name, IReadOnlyList<JumpItem> Items)> categories)
    {
        var rows = new List<MacDockMenuEntry>();
        foreach (var (name, items) in categories)
        {
            if (items.Count == 0)
            {
                continue;
            }

            if (rows.Count > 0)
            {
                rows.Add(new(MacDockMenuKind.Separator, string.Empty, null));
            }

            if (!string.IsNullOrEmpty(name))
            {
                rows.Add(new(MacDockMenuKind.Heading, name, null));
            }

            foreach (var item in items)
            {
                rows.Add(RowOf(item));
            }
        }

        return rows;
    }

    /// <summary>Decides whether the dock menu takes a task.</summary>
    /// <param name="task">The task.</param>
    /// <param name="isTasksCategory">Whether the task is in the tasks category.</param>
    /// <param name="reason">Receives why the task is not taken.</param>
    /// <returns>True for a task with a title, and for a task without one in the tasks category, which is a separator.</returns>
    private static bool AcceptsTask(JumpTask task, bool isTasksCategory, out JumpItemRejectionReason reason)
    {
        var untitled = string.IsNullOrWhiteSpace(task.Title);
        reason = untitled && !isTasksCategory ? JumpItemRejectionReason.InvalidItem : JumpItemRejectionReason.None;
        return reason == JumpItemRejectionReason.None;
    }

    /// <summary>Makes the row of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>A line for a task without a title, else a row that runs the item.</returns>
    private static MacDockMenuEntry RowOf(JumpItem item) =>
        item is JumpTask { Title: var title } && string.IsNullOrWhiteSpace(title)
            ? new(MacDockMenuKind.Separator, string.Empty, null)
            : new(MacDockMenuKind.Item, TitleOf(item), item);
}
