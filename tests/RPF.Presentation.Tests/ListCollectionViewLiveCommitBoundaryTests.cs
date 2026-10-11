// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks public edit commits whose restricted searches cross native block boundaries.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveCommitBoundaryTests
{
    /// <summary>Preserves native prefix/suffix moves at the retained block boundaries.</summary>
    /// <param name="count">The sorted occurrence population.</param>
    /// <param name="oldIndex">The edited occurrence's initial rank.</param>
    /// <param name="updatedKey">The committed key.</param>
    /// <param name="target">The native final rank.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(65, 63, 65, 64)]
    [Arguments(128, 63, 65, 64)]
    [Arguments(350, 63, 130, 129)]
    [Arguments(350, 130, 64, 64)]
    public async Task CommitEditCrossesNativeBlockBoundary(int count, int oldIndex, int updatedKey, int target)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(count, oldIndex, updatedKey));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        var observed = await completion.Task;
        await Assert.That(observed).IsEqualTo($"Move:{oldIndex}>{target};index={target}");
    }

    /// <summary>Captures the public move and final rank before deferred live shaping runs.</summary>
    /// <param name="count">The sorted occurrence population.</param>
    /// <param name="oldIndex">The edited occurrence's initial rank.</param>
    /// <param name="updatedKey">The committed key.</param>
    /// <returns>The public trace.</returns>
    private static string Observe(int count, int oldIndex, int updatedKey)
    {
        var rows = new Row[count];
        for (var index = 0; index < count; index++)
        {
            rows[index] = new(index);
        }

        var view = new ListCollectionView(new ObservableCollection<Row>(rows))
        {
            CustomSort = new RowComparer(),
            IsLiveSorting = true,
        };
        var trace = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => trace.Add($"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
        var changed = rows[oldIndex];
        view.EditItem(changed);
        changed.Key = updatedKey;
        view.CommitEdit();
        return $"{string.Join("|", trace)};index={view.IndexOf(changed)}";
    }

    /// <summary>A mutable edit payload; CommitEdit itself requests the restricted search.</summary>
    /// <param name="key">The initial sorting key.</param>
    private sealed class Row(int key)
    {
        /// <summary>Gets or sets the edited sorting key.</summary>
        public int Key { get; set; } = key;
    }

    /// <summary>The custom comparison observed by both the native and RPF collection views.</summary>
    private sealed class RowComparer : IComparer
    {
        /// <inheritdoc/>
        public int Compare(object? x, object? y) => ((Row)x!).Key.CompareTo(((Row)y!).Key);
    }
}
