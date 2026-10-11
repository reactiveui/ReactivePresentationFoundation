// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.Windows.Media;

/// <summary>Retains the shared decoded bytes for recently used package font URIs.</summary>
internal static class OpenTypeFontPackageCache
{
    /// <summary>The number of package fonts retained by WPF's font source cache.</summary>
    private const int Capacity = 10;

    /// <summary>The lock protecting cache membership and recency.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The cached fonts ordered from most to least recently used.</summary>
    private static readonly LinkedList<(Uri Uri, byte[] Bytes)> Entries = new();

    /// <summary>Gets the shared bytes and refreshes the entry's recency.</summary>
    /// <param name="uri">The fragment-free package font URI.</param>
    /// <returns>The decoded bytes, or <see langword="null"/> when absent.</returns>
    internal static byte[]? Get(Uri uri)
    {
        lock (Gate)
        {
            return GetAndRefresh(uri);
        }
    }

    /// <summary>Publishes decoded bytes for a package font.</summary>
    /// <param name="uri">The fragment-free package font URI.</param>
    /// <param name="bytes">The fully read and decoded bytes to share with callers.</param>
    internal static void Add(Uri uri, byte[] bytes)
    {
        lock (Gate)
        {
            // Keep the shared buffer if another load published it while this one was reading.
            if (GetAndRefresh(uri) is not null)
            {
                return;
            }

            _ = Entries.AddFirst((uri, bytes));
            if (Entries.Count > Capacity)
            {
                Entries.RemoveLast();
            }
        }
    }

    /// <summary>Finds and promotes an entry while the caller holds the cache lock.</summary>
    /// <param name="uri">The fragment-free package font URI.</param>
    /// <returns>The shared bytes, or <see langword="null"/> when absent.</returns>
    private static byte[]? GetAndRefresh(Uri uri)
    {
        // With at most ten entries, a short scan avoids maintaining a separate URI index.
        for (var entry = Entries.First; entry is not null; entry = entry.Next)
        {
            if (entry.Value.Uri == uri)
            {
                Entries.Remove(entry);
                Entries.AddFirst(entry);
                return entry.Value.Bytes;
            }
        }

        return null;
    }
}
