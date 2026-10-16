// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Preserves each original payload assertion in a bounded assertion helper.</summary>
public sealed partial class ResourceDictionaryInitializationTests
{
    /// <summary>Finds exactly one event with the requested action.</summary>
    /// <param name="changes">The actual captured events.</param>
    /// <param name="action">The required action.</param>
    /// <returns>The unique captured event.</returns>
    private static NotifyCollectionChangedEventArgs OnlyChange(List<NotifyCollectionChangedEventArgs> changes, NotifyCollectionChangedAction action)
    {
        NotifyCollectionChangedEventArgs? found = null;
        foreach (var change in changes)
        {
            if (change.Action != action)
            {
                continue;
            }

            if (found is not null)
            {
                throw new InvalidOperationException("The collection action was repeated unexpectedly.");
            }

            found = change;
        }

        return found ?? throw new InvalidOperationException("The expected collection action was absent.");
    }

    /// <summary>Checks the actual insertion payload.</summary>
    /// <param name="added">The observed insertion event.</param>
    /// <param name="first">The inserted dictionary.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertAddedChange(NotifyCollectionChangedEventArgs added, ResourceDictionary first) =>
        await Assert.That(added.NewStartingIndex == 0 && added.OldStartingIndex == -1 && added.NewItems is { Count: 1 } && ReferenceEquals(added.NewItems[0], first)).IsTrue();

    /// <summary>Checks the actual move payload.</summary>
    /// <param name="moved">The observed move event.</param>
    /// <param name="last">The moved dictionary.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertMovedChange(NotifyCollectionChangedEventArgs moved, ResourceDictionary last) =>
        await Assert.That(moved.NewStartingIndex == 0 && moved.OldStartingIndex == 1 && moved.NewItems is { Count: 1 } && ReferenceEquals(moved.NewItems[0], last)).IsTrue();

    /// <summary>Checks the actual replacement payload.</summary>
    /// <param name="replaced">The observed replacement event.</param>
    /// <param name="first">The newly inserted dictionary.</param>
    /// <param name="last">The previous dictionary.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertReplacedChange(NotifyCollectionChangedEventArgs replaced, ResourceDictionary first, ResourceDictionary last) =>
        await Assert.That(replaced.NewStartingIndex == 0 && replaced.OldStartingIndex == 0 && replaced.NewItems is { Count: 1 } && ReferenceEquals(replaced.NewItems[0], first) &&
            replaced.OldItems is { Count: 1 } && ReferenceEquals(replaced.OldItems[0], last)).IsTrue();

    /// <summary>Checks the actual removal payload.</summary>
    /// <param name="removed">The observed removal event.</param>
    /// <param name="first">The removed dictionary.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertRemovedChange(NotifyCollectionChangedEventArgs removed, ResourceDictionary first) =>
        await Assert.That(removed.NewStartingIndex == -1 && removed.OldStartingIndex == 1 && removed.OldItems is { Count: 1 } && ReferenceEquals(removed.OldItems[0], first)).IsTrue();

    /// <summary>Checks the actual reset payload.</summary>
    /// <param name="reset">The observed reset event.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertResetChange(NotifyCollectionChangedEventArgs reset) =>
        await Assert.That(reset.NewStartingIndex == -1 && reset.OldStartingIndex == -1 && reset.NewItems is null && reset.OldItems is null).IsTrue();
}
