// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>Checks reference-based interval caching and overlap replacement.</summary>
public sealed class TerminalTextRunCacheStorageTests
{
    /// <summary>Checks that replacing an overlapping interval discards its full tail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingFetchedEndClearsOldTailAndPreservesPrefix()
    {
        const int OriginalStart = 6;
        const int OriginalLength = 5;
        const int ReplacementStart = 4;
        const int ReplacementEnd = 9;
        var storage = new TerminalTextRunCacheStorage();
        var original = new TextEndOfParagraph(OriginalLength);
        var replacement = new TextEndOfLine(OriginalLength);
        storage.Set(OriginalStart, original);
        storage.Set(ReplacementStart, replacement);
        await Assert.That(storage.Get(OriginalStart)).IsEqualTo(((TextEndOfLine?)replacement, ReplacementEnd - OriginalStart));
        await Assert.That(storage.Get(ReplacementEnd).Run).IsNull();
        storage.Set(OriginalStart, original);
        await Assert.That(storage.Get(ReplacementStart)).IsEqualTo(((TextEndOfLine?)replacement, OriginalStart - ReplacementStart));
        await Assert.That(storage.Get(OriginalStart)).IsEqualTo(((TextEndOfLine?)original, OriginalLength));
    }

    /// <summary>Checks endpoint boundaries, gaps and reference-only coalescing.</summary>
    /// <param name="shared">Whether the adjacent runs share identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdjacentIntervalsRespectReferenceIdentityAndChanges(bool shared)
    {
        const int First = 2;
        const int Second = 4;
        const int Length = 2;
        const int Later = 10;
        var storage = new TerminalTextRunCacheStorage();
        var first = new TextEndOfParagraph(Length);
        var second = shared ? first : new TextEndOfParagraph(Length);
        storage.Set(Second, second);
        storage.Set(First, first);
        storage.Set(Later, first);
        await Assert.That(storage.Get(First).Length).IsEqualTo(shared ? Length + Length : Length);
        await Assert.That(storage.Get(Second).Length).IsEqualTo(Length);
        await Assert.That(storage.Get(Second + Length).Run).IsNull();
        storage.Change(-1, 0, 0);
        storage.Change(int.MaxValue, 0, 0);
        await Assert.That(storage.Get(Later).Run).IsEqualTo(first);
        storage.Change(Second, int.MinValue, int.MaxValue);
        await Assert.That(storage.Get(First).Run).IsEqualTo(shared ? null : first);
        await Assert.That(storage.Get(Second).Run).IsNull();
        await Assert.That(storage.Get(Later).Run).IsNull();
    }

    /// <summary>Checks large terminal intervals occupy one span and support interior suffixes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LargeRunUsesIntervalAndChangeClearsContainingSpan()
    {
        var storage = new TerminalTextRunCacheStorage();
        var run = new TextEndOfParagraph(int.MaxValue);
        storage.Set(0, run);
        await Assert.That(storage.Get(1)).IsEqualTo(((TextEndOfLine?)run, int.MaxValue - 1));
        await Assert.That(storage.Get(int.MaxValue).Run).IsNull();
        storage.Change(int.MaxValue - 1, 0, 0);
        await Assert.That(storage.Get(0).Run).IsNull();
    }
}
