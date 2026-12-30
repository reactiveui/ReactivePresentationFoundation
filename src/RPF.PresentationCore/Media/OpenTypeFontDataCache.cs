// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Windows.Media;

/// <summary>
/// Shares the parsed font data of font files between the typefaces that name the same file, so that a document with many
/// <c>Glyphs</c> elements reads and parses a font file once instead of once for each element.
/// </summary>
/// <remarks>
/// The cache owns nothing that it hands out: <see cref="OpenTypeFontData"/> is immutable (its bytes are never exposed and its lazy tables
/// publish once under a lock), so a typeface keeps the data it was given after the cache evicts it. An entry is valid only for the
/// <see cref="FontFileStamp"/> that was read together with its bytes; a file that was replaced, extended or touched is read again, and the
/// stale entry is dropped. The number of entries and the sum of their byte counts are bounded; the least recently used entries are
/// evicted first, and data larger than the byte bound is not retained. All members are thread safe.
/// </remarks>
internal sealed class OpenTypeFontDataCache
{
    /// <summary>The number of font faces that the shared cache retains.</summary>
    private const int SharedMaximumEntries = 16;

    /// <summary>The sum of the font bytes that the shared cache retains: 64 MiB.</summary>
    private const long SharedMaximumBytes = 64L * 1024 * 1024;

    /// <summary>The lock that protects the entries, the byte total and the use clock.</summary>
    private readonly Lock _gate = new();

    /// <summary>The cached faces by file path and face index.</summary>
    private readonly Dictionary<Key, Entry> _entries = [with(SharedMaximumEntries + 1)];

    /// <summary>The largest number of retained entries.</summary>
    private readonly int _maximumEntries;

    /// <summary>The largest sum of the font bytes of the retained entries.</summary>
    private readonly long _maximumBytes;

    /// <summary>The sum of the font bytes of the retained entries.</summary>
    private long _retainedBytes;

    /// <summary>The counter that orders the use of the entries.</summary>
    private long _clock;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontDataCache"/> class.</summary>
    /// <param name="maximumEntries">The largest number of faces to retain.</param>
    /// <param name="maximumBytes">The largest sum of the font bytes to retain.</param>
    internal OpenTypeFontDataCache(int maximumEntries, long maximumBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumEntries);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        _maximumEntries = maximumEntries;
        _maximumBytes = maximumBytes;
    }

    /// <summary>Gets the cache that all typefaces of the process share.</summary>
    internal static OpenTypeFontDataCache Shared { get; } = new(SharedMaximumEntries, SharedMaximumBytes);

    /// <summary>Gets the number of retained faces.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>Gets the sum of the font bytes of the retained faces.</summary>
    internal long RetainedBytes
    {
        get
        {
            lock (_gate)
            {
                return _retainedBytes;
            }
        }
    }

    /// <summary>Finds the data of a face that was read from a file in its current state.</summary>
    /// <param name="path">The local path of the font file.</param>
    /// <param name="faceIndex">The face index, with the named instance in the high 16 bits.</param>
    /// <param name="rounded">Whether the snapshot uses family-selected design coordinates.</param>
    /// <param name="stamp">The current state of the file.</param>
    /// <param name="data">The shared data when the entry matches the stamp.</param>
    /// <returns><see langword="true"/> when a valid entry was found; an entry of another file state is dropped.</returns>
    internal bool TryGet(string path, uint faceIndex, FontFileStamp stamp, [NotNullWhen(true)] out OpenTypeFontData? data, bool rounded = false)
    {
        var key = new Key(path, faceIndex, rounded);
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                if (entry.Stamp == stamp)
                {
                    Touch(entry);
                    data = entry.Data;
                    return true;
                }

                _ = _entries.Remove(key);
                _retainedBytes -= entry.Data.ByteCount;
            }
        }

        data = null;
        return false;
    }

    /// <summary>Publishes the data of a face that was read from a file.</summary>
    /// <param name="path">The local path of the font file.</param>
    /// <param name="faceIndex">The face index, with the named instance in the high 16 bits.</param>
    /// <param name="rounded">Whether the snapshot uses family-selected design coordinates.</param>
    /// <param name="stamp">The state of the file when its bytes were read.</param>
    /// <param name="data">The parsed data.</param>
    /// <returns>The data to use: an entry that another thread published for the same stamp, or <paramref name="data"/>.</returns>
    internal OpenTypeFontData Add(string path, uint faceIndex, FontFileStamp stamp, OpenTypeFontData data, bool rounded = false)
    {
        ArgumentNullException.ThrowIfNull(data);
        var cost = data.ByteCount;
        if (cost > _maximumBytes)
        {
            return data;
        }

        var key = new Key(path, faceIndex, rounded);
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var existing))
            {
                if (existing.Stamp == stamp)
                {
                    Touch(existing);
                    return existing.Data;
                }

                _retainedBytes -= existing.Data.ByteCount;
            }

            var added = new Entry(stamp, data);
            Touch(added);
            _entries[key] = added;
            _retainedBytes += cost;
            while (_entries.Count > _maximumEntries || _retainedBytes > _maximumBytes)
            {
                EvictLeastRecentlyUsed();
            }

            return data;
        }
    }

    /// <summary>Drops every entry; the typefaces that hold data keep it.</summary>
    internal void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _retainedBytes = 0;
        }
    }

    /// <summary>Marks an entry as the most recently used while the caller holds the lock.</summary>
    /// <param name="entry">The entry.</param>
    private void Touch(Entry entry)
    {
        _clock++;
        entry.LastUse = _clock;
    }

    /// <summary>Removes the entry that was used longest ago while the caller holds the lock.</summary>
    private void EvictLeastRecentlyUsed()
    {
        var oldest = default(Key);
        Entry? oldestEntry = null;
        foreach (var pair in _entries)
        {
            if (oldestEntry is null || pair.Value.LastUse < oldestEntry.LastUse)
            {
                oldest = pair.Key;
                oldestEntry = pair.Value;
            }
        }

        if (oldestEntry is not null)
        {
            _ = _entries.Remove(oldest);
            _retainedBytes -= oldestEntry.Data.ByteCount;
        }
    }

    /// <summary>The identity of a face in the cache.</summary>
    /// <param name="Path">The local path of the font file.</param>
    /// <param name="FaceIndex">The face index, with the named instance in the high 16 bits.</param>
    /// <param name="Rounded">Whether the snapshot uses family-selected design coordinates.</param>
    private readonly record struct Key(string Path, uint FaceIndex, bool Rounded);

    /// <summary>A retained face.</summary>
    /// <param name="stamp">The state of the file that the data was read from.</param>
    /// <param name="data">The parsed data.</param>
    private sealed class Entry(FontFileStamp stamp, OpenTypeFontData data)
    {
        /// <summary>Gets the state of the file that the data was read from.</summary>
        internal FontFileStamp Stamp { get; } = stamp;

        /// <summary>Gets the parsed data.</summary>
        internal OpenTypeFontData Data { get; } = data;

        /// <summary>Gets or sets the value of the use clock at the last use.</summary>
        internal long LastUse { get; set; }
    }
}
