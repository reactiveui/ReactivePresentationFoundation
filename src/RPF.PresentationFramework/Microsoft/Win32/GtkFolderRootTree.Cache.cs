// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <content>Manages cached tree paths and retry deadlines.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Merges scan and descendant priorities without promoting unrelated descendants.</summary>
    /// <param name="existing">The pending invalidation.</param>
    /// <param name="incoming">The new invalidation.</param>
    /// <returns>The combined recursive and priority flags.</returns>
    private static byte MergeInvalidation(byte existing, byte incoming)
    {
        var recursive = (existing | incoming) & RecursiveInvalidation;
        var scan = existing & incoming & PeriodicInvalidation;
        var existingDescendants = (existing & RecursiveInvalidation) != 0 ? existing : PeriodicDescendants;
        var incomingDescendants = (incoming & RecursiveInvalidation) != 0 ? incoming : PeriodicDescendants;
        var descendants = recursive != 0 ? existingDescendants & incomingDescendants & PeriodicDescendants : 0;
        return (byte)(recursive | scan | descendants);
    }

    /// <summary>Removes and returns due retries up to the requested limit.</summary>
    /// <param name="retries">The earliest retry times.</param>
    /// <param name="limit">The maximum number to return.</param>
    /// <returns>The paths ready for retry.</returns>
    private static List<string> TakeDueRetries(Dictionary<string, long> retries, int limit)
    {
        var now = Environment.TickCount64;
        List<string> due = [];
        foreach (var entry in retries)
        {
            if (entry.Value > now)
            {
                continue;
            }

            due.Add(entry.Key);
            if (due.Count == limit)
            {
                break;
            }
        }

        foreach (var folder in due)
        {
            _ = retries.Remove(folder);
        }

        return due;
    }

    /// <summary>Removes cached entries for a subtree.</summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <param name="entries">The cached entries.</param>
    /// <param name="folder">The removed subtree root.</param>
    /// <param name="prefix">The descendant prefix.</param>
    private static void ForgetSubtreeEntries<T>(Dictionary<string, T> entries, string folder, string prefix)
    {
        List<string> removed = [];
        foreach (var path in entries.Keys)
        {
            if (string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal))
            {
                removed.Add(path);
            }
        }

        foreach (var path in removed)
        {
            _ = entries.Remove(path);
        }
    }
}
