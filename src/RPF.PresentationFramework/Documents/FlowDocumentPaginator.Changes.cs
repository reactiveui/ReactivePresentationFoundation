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

    /// <summary>The published layout being hashed before its copy can be edited.</summary>
    private RichTextBox.IBandFingerprints? _previousPass;

    /// <summary>The candidate layout being hashed before its pages can be compared.</summary>
    private RichTextBox.IBandFingerprints? _candidatePass;

    /// <summary>First unpublished page still to compare, or minus one before comparison.</summary>
    private int _nextComparison = -1;

    /// <summary>First differing page, or minus one when no difference has been seen.</summary>
    private int _firstDifference;

    /// <summary>Last differing page.</summary>
    private int _lastDifference;

    /// <summary>Fingerprints of the completed layout that are still awaiting publication.</summary>
    private ulong[]? _pendingPrints;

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

    /// <summary>Locates the page containing a column in a complete page map.</summary>
    /// <param name="pages">Published or pending page ranges.</param>
    /// <param name="slab">Column index or minus one for an empty document.</param>
    /// <returns>The zero-based page index.</returns>
    private static int FindPage(List<PageRange> pages, int slab)
    {
        var low = 0;
        var high = pages.Count - 1;
        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            var range = pages[middle];
            if (slab < range.First + range.Count)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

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

    /// <summary>Discards any unfinished comparison when the document changes.</summary>
    private void ResetComparison()
    {
        _previousPass = null;
        _candidatePass = null;
        _nextComparison = -1;
        _pendingPrints = null;
        _firstDifference = -1;
        _lastDifference = -1;
    }

    /// <summary>Preserves the published layout before a reused editor changes it.</summary>
    /// <param name="deadline">When to yield.</param>
    /// <returns>Whether the run can start updating the layout.</returns>
    private bool PreparePreviousPrints(long deadline)
    {
        if (_pages.Count == 0 || !HasPagesChangedHandlers || HasKeptPrintsFromStart() || _committedHostStale)
        {
            return true;
        }

        _previousPass ??= _layoutHost?.BeginBandFingerprints(_slabs.Count, 0);
        if (_previousPass is null)
        {
            return true;
        }

        if (!_previousPass.Advance(CollectionsMarshal.AsSpan(_slabs), deadline))
        {
            return false;
        }

        _printed = _previousPass.Result;
        _previousPass = null;
        return true;
    }

    /// <summary>Compares completed page ranges while both layouts are still available.</summary>
    /// <param name="run">The unpublished pagination.</param>
    /// <param name="deadline">When to yield to the dispatcher.</param>
    /// <param name="change">The event range to publish with the new pages.</param>
    /// <returns>Whether all needed pages have been compared.</returns>
    private bool ComparePages(FlowPaginationRun run, long deadline, out (int Start, int Count)? change)
    {
        change = null;
        if (_pages.Count == 0 || !HasPagesChangedHandlers)
        {
            return true;
        }

        if (_actualSize != run.ActualSize || _paginatedKey != run.Key)
        {
            if (!_allReported)
            {
                change = (0, FollowingPagesCount);
            }

            return true;
        }

        var common = Math.Min(_pages.Count, _pendingPages.Count);
        if (_nextComparison < 0 && !BeginComparison(run, common, deadline))
        {
            return false;
        }

        if (_pendingPrints is null)
        {
            change = (_nextComparison, FollowingPagesCount);
            return true;
        }

        if (!CompareRanges(run, common, deadline))
        {
            return false;
        }

        change = GetChangedRange(_firstDifference, _lastDifference, common, _pages.Count != _pendingPages.Count);
        return true;
    }

    /// <summary>Finds the first affected page and prepares the two sets of column hashes.</summary>
    /// <param name="run">Unpublished layout.</param>
    /// <param name="common">Number of pages in both layouts.</param>
    /// <param name="deadline">When to yield.</param>
    /// <returns>Whether hashing is finished.</returns>
    private bool BeginComparison(FlowPaginationRun run, int common, long deadline)
    {
        var firstSlab = Math.Min(Math.Min(run.ReusedBands, _slabs.Count), run.Slabs.Count - 1);
        var page = Math.Min(FindPage(_pendingPages, firstSlab), common - 1);
        var firstBand = _pendingPages[page].First;
        if (!PreparePreviousPrints(deadline))
        {
            return false;
        }

        _candidatePass ??= run.LayoutHost?.BeginBandFingerprints(run.Slabs.Count, firstBand);
        if (_printed is null || _candidatePass is null)
        {
            _nextComparison = page;
            return true;
        }

        if (!_candidatePass.Advance(CollectionsMarshal.AsSpan(run.Slabs), deadline))
        {
            return false;
        }

        _pendingPrints = _candidatePass.Result;
        _candidatePass = null;
        Array.Copy(_printed, _pendingPrints, Math.Min(_printed.Length, firstBand));
        _nextComparison = page;
        return deadline == long.MaxValue || Stopwatch.GetTimestamp() < deadline;
    }

    /// <summary>Advances the comparison without publishing partial results.</summary>
    /// <param name="run">Unpublished layout.</param>
    /// <param name="common">Number of pages in both layouts.</param>
    /// <param name="deadline">When to yield.</param>
    /// <returns>Whether all common pages have been compared.</returns>
    private bool CompareRanges(FlowPaginationRun run, int common, long deadline)
    {
        var slabs = CollectionsMarshal.AsSpan(run.Slabs);
        var previous = CollectionsMarshal.AsSpan(_slabs);
        while (_nextComparison < common)
        {
            var page = _nextComparison++;
            if (GetPagePrint(previous, _pages[page], _printed!) != GetPagePrint(slabs, _pendingPages[page], _pendingPrints!))
            {
                _firstDifference = _firstDifference < 0 ? page : _firstDifference;
                _lastDifference = page;
            }

            if (_nextComparison < common && deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
            {
                return false;
            }
        }

        return true;
    }
}
