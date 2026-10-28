// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks duplicate live-sort notifications after equal-key sorting and source replacement.</summary>
[NotInParallel]
public sealed class ListCollectionViewDuplicateLiveOrderTests
{
    /// <summary>Preserves native registration order when one object occupies multiple sorted slots.</summary>
    /// <param name="count">The occurrence count across native sort and tree boundaries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(65)]
    [Arguments(129)]
    [Arguments(350)]
    public async Task ReplacementDuplicateQueuesAfterExistingRegistrations(int count)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(count));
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
        var actual = await completion.Task;
        const int firstSplitCount = 65;
        const int secondSplitCount = 129;
        var moves = count switch
        {
            firstSplitCount => "2>64|13>63|25>62|37>61|49>60|0>62",
            secondSplitCount => "2>128|13>127|25>126|37>125|49>124|60>126|72>125|84>125|96>124|108>124|0>126",
            _ => "46>349|57>348|69>347|81>346|93>345|104>345|116>345|128>345|140>345|152>345|" +
                "165>345|177>347|189>347|201>347|213>347|41>347|28>347|15>347|2>347|228>346|" +
                "241>346|253>346|265>346|277>346|289>346|300>346|312>345|0>346",
        };
        await Assert.That(actual).IsEqualTo($"{moves};identities=True;retained=True;tail=True");
    }

    /// <summary>Records the exact public move receipt observed on native WPF 10 and 11.</summary>
    /// <param name="count">The source population.</param>
    /// <returns>The move order, payload identity and final order invariants.</returns>
    private static string Observe(int count)
    {
        const int duplicateInterval = 13;
        var shared = new Row();
        var source = new ObservableCollection<Row>();
        for (var index = 0; index < count; index++)
        {
            source.Add(index % duplicateInterval == 0 ? shared : new Row());
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        source[1] = shared;
        var retained = new List<Row>();
        foreach (Row row in view)
        {
            if (!ReferenceEquals(row, shared))
            {
                retained.Add(row);
            }
        }

        var duplicateCount = count - retained.Count;
        var moves = new List<string>();
        var identities = true;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            moves.Add($"{args.OldStartingIndex}>{args.NewStartingIndex}");
            identities &= args.Action == NotifyCollectionChangedAction.Move &&
                args.OldItems?.Count == 1 && args.NewItems?.Count == 1 &&
                ReferenceEquals(args.OldItems[0], shared) && ReferenceEquals(args.NewItems[0], shared);
        };
        shared.Key = 1;
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        var retainedOrder = true;
        for (var index = 0; index < retained.Count; index++)
        {
            retainedOrder &= ReferenceEquals(view.GetItemAt(index), retained[index]);
        }

        var duplicateTail = view.Count - retained.Count == duplicateCount;
        for (var index = retained.Count; index < view.Count; index++)
        {
            duplicateTail &= ReferenceEquals(view.GetItemAt(index), shared);
        }

        return $"{string.Join("|", moves)};identities={identities};retained={retainedOrder};tail={duplicateTail}";
    }

    /// <summary>An observable sort key shared by several source occurrences.</summary>
    private sealed class Row : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the live sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        }
    }
}
