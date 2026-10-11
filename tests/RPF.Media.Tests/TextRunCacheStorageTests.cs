// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>Checks the connection between a public cache and formatter-owned storage.</summary>
public sealed class TextRunCacheStorageTests
{
    /// <summary>Changes reach the current storage until invalidation detaches it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidationStopsNotificationsToPriorStorage()
    {
        const int added = 3;
        const int removed = 2;
        const int laterIndex = 5;
        var storage = new RecordingStorage();
        var cache = new TextRunCache { Storage = storage };

        cache.Change(-1, added, removed);
        await Assert.That(storage.Changes).IsEqualTo(1);
        await Assert.That(storage.LastChange).IsEqualTo((-1, added, removed));

        cache.Invalidate();
        cache.Change(laterIndex, 0, 1);
        await Assert.That(storage.Changes).IsEqualTo(1);
        await Assert.That(cache.Storage).IsNull();
    }

    /// <summary>Records notifications without imposing validation on their arguments.</summary>
    private sealed class RecordingStorage : ITextRunCacheStorage
    {
        /// <summary>Gets the number of change notifications.</summary>
        public int Changes { get; private set; }

        /// <summary>Gets the most recently supplied change.</summary>
        public (int Index, int Addition, int Removal) LastChange { get; private set; }

        /// <inheritdoc />
        public void Change(int textSourceCharacterIndex, int addition, int removal)
        {
            Changes++;
            LastChange = (textSourceCharacterIndex, addition, removal);
        }
    }
}
