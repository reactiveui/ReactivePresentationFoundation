// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs (ApplyList, AddCategory, RejectEverything).
using System.Collections.Generic;
using RPF.Presentation;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Applies the jump list through the backend of the platform.</summary>
public sealed partial class JumpList
{
    /// <summary>Copies the removed items the platform could convert.</summary>
    /// <param name="listed">The removed items, with a null for each that could not be converted.</param>
    /// <returns>The items that could be converted.</returns>
    private static List<JumpItem> ToRemovedList(IReadOnlyList<JumpItem> listed)
    {
        var items = new List<JumpItem>(listed.Count);
        foreach (var item in listed)
        {
            if (item is not null)
            {
                items.Add(item);
            }
        }

        return items;
    }

    /// <summary>Checks whether the user removed an item earlier.</summary>
    /// <param name="removed">The removed items.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether the list of removed items holds the same entry.</returns>
    private static bool WasRemoved(IReadOnlyList<JumpItem> removed, JumpItem item)
    {
        foreach (var listed in removed)
        {
            if (listed is not null && JumpItemRules.IsSameEntry(item, listed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Offers one category to the session and records which of its items were taken.</summary>
    /// <param name="session">The session.</param>
    /// <param name="items">The items of the category.</param>
    /// <param name="successList">Receives the accepted items, last first.</param>
    /// <param name="rejected">Receives the rejected items.</param>
    /// <param name="reasons">Receives the reason for each rejected item.</param>
    private static void AddCategory(IJumpListSession session, List<JumpItem> items, List<JumpItem> successList, List<JumpItem> rejected, List<JumpItemRejectionReason> reasons)
    {
        var refused = new List<JumpItem>();
        var refusedReasons = new List<JumpItemRejectionReason>();
        session.AddCategory(items[0].CustomCategory, items, refused, refusedReasons);
        var refusedSet = new HashSet<JumpItem>(refused);
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (!refusedSet.Contains(items[i]))
            {
                successList.Add(items[i]);
            }
        }

        rejected.AddRange(refused);
        reasons.AddRange(refusedReasons);
    }

    /// <summary>Finds the list of a category, adding it when it does not exist yet.</summary>
    /// <param name="categories">The categories.</param>
    /// <param name="name">The name of the category, or null or empty for the tasks category.</param>
    /// <returns>The list of the category.</returns>
    private static List<JumpItem> FindCategory(List<List<JumpItem>> categories, string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return categories[0];
        }

        foreach (var list in categories)
        {
            if (list.Count > 0 && list[0].CustomCategory == name)
            {
                return list;
            }
        }

        var created = new List<JumpItem>();
        categories.Add(created);
        return created;
    }

    /// <summary>Applies the list: groups the items into categories, offers them to the backend and reports what it did not take.</summary>
    private void ApplyList()
    {
        var backend = PresentationRuntime.JumpListBackend;
        List<JumpItem> successList = null;
        List<JumpItem> rejected = null;
        List<JumpItemRejectionReason> reasons = null;
        IReadOnlyList<JumpItem> removed = null;
        try
        {
            using var session = backend?.Begin();
            if (session is null)
            {
                // The platform has no jump list, which WPF treats like a Windows version without them.
                RejectEverything();
                return;
            }

            removed = ToRemovedList(session.RemovedItems);
            successList = [with(JumpItems.Count)];
            rejected = [with(JumpItems.Count)];
            reasons = [with(JumpItems.Count)];
            var categories = GroupIntoCategories(session.RemovedItems, rejected, reasons);

            // Categories are added bottom-up, and the tasks category, which has no name, is always at the bottom.
            categories.Reverse();
            session.AppendKnownCategories(ShowFrequentCategory, ShowRecentCategory);
            foreach (var category in categories)
            {
                if (category.Count > 0)
                {
                    AddCategory(session, category, successList, rejected, reasons);
                }
            }

            session.Commit();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A jump list the shell refuses must not make the application fail in its startup path, so everything is rejected instead.
            RejectEverything();
            return;
        }

        // The items were added in reverse, so that applying the list again results in the same order.
        successList.Reverse();
        JumpItems = successList;
        RaiseRejected(rejected, reasons);
        RaiseRemoved(removed);
    }

    /// <summary>Groups the items by category and sets aside those that cannot be shown.</summary>
    /// <param name="removedByUser">The items the user removed, which are not added again.</param>
    /// <param name="rejected">Receives the items that were set aside.</param>
    /// <param name="reasons">Receives the reason for each.</param>
    /// <returns>The categories in order, the tasks category first.</returns>
    private List<List<JumpItem>> GroupIntoCategories(IReadOnlyList<JumpItem> removedByUser, List<JumpItem> rejected, List<JumpItemRejectionReason> reasons)
    {
        var categories = new List<List<JumpItem>> { new() };
        foreach (var item in JumpItems)
        {
            if (item is null || !JumpItemRules.IsValid(item))
            {
                rejected.Add(item);
                reasons.Add(JumpItemRejectionReason.InvalidItem);
                continue;
            }

            if (WasRemoved(removedByUser, item))
            {
                rejected.Add(item);
                reasons.Add(JumpItemRejectionReason.RemovedByUser);
                continue;
            }

            FindCategory(categories, item.CustomCategory).Add(item);
        }

        return categories;
    }

    /// <summary>Raises the event for the items that were rejected.</summary>
    /// <param name="rejected">The rejected items.</param>
    /// <param name="reasons">The reason for each.</param>
    private void RaiseRejected(List<JumpItem> rejected, List<JumpItemRejectionReason> reasons)
    {
        var handler = JumpItemsRejected;
        if (rejected.Count == 0 || handler is null)
        {
            return;
        }

        handler(this, new(rejected, reasons));
    }

    /// <summary>Raises the event for the items that the user removed.</summary>
    /// <param name="removed">The removed items.</param>
    private void RaiseRemoved(IReadOnlyList<JumpItem> removed)
    {
        var handler = JumpItemsRemovedByUser;
        if (removed.Count == 0 || handler is null)
        {
            return;
        }

        handler(this, new([.. removed]));
    }

    /// <summary>Rejects every item as invalid and empties the list.</summary>
    private void RejectEverything()
    {
        var handler = JumpItemsRejected;
        if (handler is null)
        {
            JumpItems.Clear();
            return;
        }

        if (JumpItems.Count == 0)
        {
            return;
        }

        var reasons = new List<JumpItemRejectionReason>(JumpItems.Count);
        for (var i = 0; i < JumpItems.Count; ++i)
        {
            reasons.Add(JumpItemRejectionReason.InvalidItem);
        }

        // The event data copies the items, so the list can be cleared before the handler runs.
        var args = new JumpItemsRejectedEventArgs(JumpItems, reasons);
        JumpItems.Clear();
        handler(this, args);
    }
}

#nullable restore annotations
