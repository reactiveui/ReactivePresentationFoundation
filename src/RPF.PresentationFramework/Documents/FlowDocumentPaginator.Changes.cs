// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace System.Windows.Documents;

/// <content>
/// Reports which pages an edit changed. WPF raises <c>PagesChanged</c> when the document is invalidated, from the first page that depends on the edit
/// to the end of the document (<c>BreakRecordTable.OnInvalidateLayout</c>). This paginator raises it when the pagination that follows an edit is complete,
/// for the pages whose drawing or document range differs from the page before: from the first of them to the last of them, and to the end when the page count changed.
/// An edit that changes no page raises no event.
/// </content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>The time in milliseconds that the background repagination waits after the last edit before it starts, so that typing does not start work that the next key makes useless.</summary>
    private const int QuietMilliseconds = 50;

    /// <summary>The page count that WPF reports for the pages from a page to the end, which may be more pages than there were.</summary>
    private const int FollowingPagesCount = int.MaxValue / 2;

    /// <summary>Stores the callback that repaginates in the background after an edit.</summary>
    private Action? _refreshCallback;

    /// <summary>Stores the timer that waits for the edits to stop.</summary>
    private DispatcherTimer? _quietTimer;

    /// <summary>Stores what the background repagination waits for.</summary>
    private RefreshState _refreshState;

    /// <summary>Stores whether an operation that runs the next slice is on the queue of the dispatcher.</summary>
    private bool _refreshQueued;

    /// <summary>Stores whether all pages were reported as changed since the last pagination, so that the pagination does not report them again.</summary>
    private bool _allReported;

    /// <summary>Stores the index of the first column that the kept hashes cover.</summary>
    private int _printedFrom;

    /// <summary>Stores whether a pagination in progress changed the copy that the editor of the last pagination holds, so that the layout of the editor no longer describes its pages.</summary>
    private bool _committedHostStale;

    /// <summary>Stores the callback that tells the paginator that the copy of the last pagination is about to change.</summary>
    private Action? _keptChangeCallback;

    /// <summary>Stores the hashes of the columns of the last pagination from the first kept column on, so that the next comparison does not hash the layout again; null when none are kept.</summary>
    private ulong[]? _printed;

    /// <summary>What the background repagination that follows an edit waits for.</summary>
    private enum RefreshState
    {
        /// <summary>Nothing: no repagination is scheduled.</summary>
        None,

        /// <summary>The edits to stop: the repagination starts when no edit came for <see cref="RefreshDelay"/>.</summary>
        WaitingForQuiet,

        /// <summary>The dispatcher: the next slice runs at background priority.</summary>
        Queued,
    }

    /// <summary>Gets or sets how long the background repagination waits after the last edit before it starts; every edit starts the wait again, and zero starts at once.</summary>
    internal TimeSpan RefreshDelay { get; set; } = TimeSpan.FromMilliseconds(QuietMilliseconds);

    /// <summary>Gets the hashes of the columns of the pagination before when they were kept for its layout.</summary>
    /// <param name="before">The pagination before.</param>
    /// <param name="firstBand">The first column that is compared.</param>
    /// <param name="kept">The hashes that the last comparison or the editor of a pagination in progress kept, or null.</param>
    /// <param name="keptFrom">The first column that the kept hashes cover.</param>
    /// <returns>The hashes, or null when they must be computed.</returns>
    private static ulong[]? GetKeptPrints(in EarlierPages before, int firstBand, ulong[]? kept, int keptFrom) =>
        kept is not null && keptFrom <= firstBand && kept.Length == before.Slabs.Length ? kept : null;

    /// <summary>Hashes what a page shows and the document range it shows.</summary>
    /// <param name="slabs">The columns of the pagination.</param>
    /// <param name="page">The columns of the page.</param>
    /// <param name="prints">The hashes of the columns.</param>
    /// <returns>The hash.</returns>
    private static ulong GetPagePrint(ReadOnlySpan<FlowSlab> slabs, PageRange page, ulong[] prints)
    {
        var print = FlowFingerprint.Start();
        print.Add(page.Count);
        for (var index = page.First; index < page.First + page.Count; index++)
        {
            var slab = slabs[index];
            print.Add((long)prints[index]);
            print.Add(slab.Height);
            print.Add(slab.TextStart);
            print.Add(slab.TextEnd);
            print.Add((long)slab.EndedBy);
            AddHoles(ref print, slab.Holes);
        }

        return print.Value;
    }

    /// <summary>Gets the range of pages to report.</summary>
    /// <param name="first">The first page that differs among the pages that both paginations have, or -1.</param>
    /// <param name="last">The last page that differs among them.</param>
    /// <param name="common">The number of pages that both paginations have.</param>
    /// <param name="countChanged">Whether the page count changed, which adds or removes the pages after the common ones.</param>
    /// <returns>The first page and the number of pages, or null when no page changed.</returns>
    private static (int Start, int Count)? GetChangedRange(int first, int last, int common, bool countChanged)
    {
        if (countChanged)
        {
            return (first < 0 ? common : first, FollowingPagesCount);
        }

        return first < 0 ? null : (first, last - first + 1);
    }

    /// <summary>Adds the ranges that a column leaves to other columns to a hash.</summary>
    /// <param name="print">The hash.</param>
    /// <param name="holes">The pairs of the first offset and the offset after the text, or null.</param>
    private static void AddHoles(ref FlowFingerprint print, int[]? holes)
    {
        for (var hole = 0; holes is not null && hole < holes.Length; hole++)
        {
            print.Add(holes[hole]);
        }
    }

    /// <summary>Reports all pages as changed.</summary>
    private void ReportAllPages()
    {
        _allReported = true;
        OnPagesChanged(new(0, FollowingPagesCount));
    }

    /// <summary>
    /// Schedules a repagination at background priority when pages were computed before and someone listens, so that the event for the pages
    /// that the edit changed is raised without a request for pages. It starts when no edit came for <see cref="RefreshDelay"/>, and the slices that run
    /// before that are dropped, so that a burst of edits costs one repagination and no slice starts while the next edit is likely to follow.
    /// </summary>
    private void ScheduleRefresh()
    {
        if (_pages.Count == 0 || !HasPagesChangedHandlers)
        {
            return;
        }

        if (RefreshDelay <= TimeSpan.Zero)
        {
            _refreshState = RefreshState.Queued;
            QueueRefresh();
            return;
        }

        _refreshState = RefreshState.WaitingForQuiet;
        var timer = _quietTimer ??= CreateQuietTimer();
        timer.Stop();
        timer.Interval = RefreshDelay;
        timer.Start();
    }

    /// <summary>Creates the timer that waits for the edits to stop.</summary>
    /// <returns>The timer, which is not running.</returns>
    private DispatcherTimer CreateQuietTimer()
    {
        var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher.CurrentDispatcher);
        timer.Tick += OnQuiet;
        return timer;
    }

    /// <summary>Starts the repagination when the edits stopped.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnQuiet(object? sender, EventArgs e)
    {
        _quietTimer?.Stop();
        if (_refreshState != RefreshState.WaitingForQuiet)
        {
            return;
        }

        _refreshState = RefreshState.Queued;
        QueueRefresh();
    }

    /// <summary>Puts an operation on the queue of the dispatcher that runs the next slice at background priority, unless one is there.</summary>
    private void QueueRefresh()
    {
        if (_refreshQueued)
        {
            return;
        }

        _refreshQueued = true;
        _refreshCallback ??= RefreshInBackground;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(_refreshCallback, DispatcherPriority.Background);
    }

    /// <summary>Does one slice of the repagination after an edit and queues the next one until the pagination is complete; an operation that an edit overtook does nothing.</summary>
    private void RefreshInBackground()
    {
        _refreshQueued = false;
        if (_refreshState != RefreshState.Queued)
        {
            return;
        }

        if (!HasPagesChangedHandlers || PaginateSlice(Stopwatch.GetTimestamp() + GetSliceTicks()))
        {
            _refreshState = RefreshState.None;
            return;
        }

        QueueRefresh();
    }

    /// <summary>Takes what the pagination before looks like when the pagination that completes is to be compared with it.</summary>
    /// <param name="run">The pagination that completes.</param>
    /// <returns>The earlier pagination, or null when no event is to be raised or the page geometry changed, which changes all pages.</returns>
    private EarlierPages? CaptureEarlierPages(FlowPaginationRun run) =>
        _pages.Count == 0 || !HasPagesChangedHandlers || _actualSize != run.ActualSize || _paginatedKey != run.Key
            ? null
            : new([.. _slabs], [.. _pages], _committedHostStale ? null : _layoutHost);

    /// <summary>Raises the event for the pages that the pagination that just completed changed.</summary>
    /// <param name="run">The pagination that completed.</param>
    /// <param name="earlier">The pagination before it, or null when the page geometry changed.</param>
    /// <param name="hadPages">Whether pages were computed before and someone listened.</param>
    private void ReportChangedPages(FlowPaginationRun run, EarlierPages? earlier, bool hadPages)
    {
        var allReported = _allReported;
        _allReported = false;

        // The hashes that are kept describe the pagination before; the pagination that completed keeps its own, or none.
        var kept = _printed;
        var keptFrom = _printedFrom;
        _printed = null;
        if (!hadPages)
        {
            return;
        }

        if (earlier is not { } before)
        {
            if (!allReported)
            {
                OnPagesChanged(new(0, FollowingPagesCount));
            }

            return;
        }

        if (FindChangedPages(run.ReusedBands, before, kept, keptFrom) is { } change)
        {
            OnPagesChanged(new(change.Start, change.Count));
        }
    }

    /// <summary>Finds the pages that differ between the pagination before and the pagination that completed, for the same page geometry.</summary>
    /// <param name="reusedBands">The number of columns at the start that the pagination took from the one before.</param>
    /// <param name="before">The pagination before it.</param>
    /// <param name="kept">The hashes of the columns of the pagination before that were kept, or null.</param>
    /// <param name="keptFrom">The first column that the kept hashes cover.</param>
    /// <returns>The first page that differs and the number of pages to report, or null when no page differs.</returns>
    private (int Start, int Count)? FindChangedPages(int reusedBands, in EarlierPages before, ulong[]? kept, int keptFrom)
    {
        // The columns before the first one that was planned again, and so the pages before the page of that column, are those of the pagination before.
        var common = Math.Min(before.Pages.Length, _pages.Count);
        var firstPage = Math.Min(GetPageOfSlab(Math.Min(Math.Min(reusedBands, before.Slabs.Length), _slabs.Count - 1)), common - 1);
        var firstBand = _pages[firstPage].First;
        var slabs = CollectionsMarshal.AsSpan(_slabs);
        var newPrints = ComputePrints(before, firstBand, kept, keptFrom, out var oldPrints);
        if (oldPrints is null || newPrints is null)
        {
            return (firstPage, FollowingPagesCount);
        }

        var first = -1;
        var last = -1;
        for (var page = firstPage; page < common; page++)
        {
            if (GetPagePrint(before.Slabs, before.Pages[page], oldPrints) == GetPagePrint(slabs, _pages[page], newPrints))
            {
                continue;
            }

            first = first < 0 ? page : first;
            last = page;
        }

        return GetChangedRange(first, last, common, before.Pages.Length != _pages.Count);
    }

    /// <summary>Hashes the columns of the pagination that completed from the first column that was planned again, and finds the hashes of the pagination before.</summary>
    /// <param name="before">The pagination before.</param>
    /// <param name="firstBand">The first column that was planned again.</param>
    /// <param name="kept">The hashes of the columns of the pagination before that were kept, or null.</param>
    /// <param name="keptFrom">The first column that the kept hashes cover.</param>
    /// <param name="oldPrints">Receives the hashes of the pagination before from the first column on, or null when its layout is gone.</param>
    /// <returns>The hashes of the pagination that completed from the first column on, or null when it holds no layout.</returns>
    private ulong[]? ComputePrints(in EarlierPages before, int firstBand, ulong[]? kept, int keptFrom, out ulong[]? oldPrints)
    {
        oldPrints = GetKeptPrints(before, firstBand, kept, keptFrom) ?? before.Host?.ComputeBandFingerprints(before.Slabs, firstBand);
        var newPrints = _layoutHost?.ComputeBandFingerprints(CollectionsMarshal.AsSpan(_slabs), firstBand);
        _printedFrom = firstBand;
        _printed = newPrints;
        if (newPrints is not null && kept is not null && keptFrom == 0 && ReferenceEquals(oldPrints, kept))
        {
            // The columns before the first one that was planned again are those of the pagination before, so their hashes are too.
            Array.Copy(kept, newPrints, Math.Min(firstBand, Math.Min(kept.Length, newPrints.Length)));
            _printedFrom = 0;
        }

        return newPrints;
    }

    /// <summary>What the pagination before a new pagination looked like.</summary>
    /// <param name="Slabs">The columns.</param>
    /// <param name="Pages">The columns of each page.</param>
    /// <param name="Host">The editor that laid the document out, which holds the layout the columns show.</param>
    private readonly record struct EarlierPages(FlowSlab[] Slabs, PageRange[] Pages, RichTextBox? Host);
}
