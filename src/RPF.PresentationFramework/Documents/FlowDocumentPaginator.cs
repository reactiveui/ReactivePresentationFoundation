// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/FlowDocumentPaginator.cs.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Data;

namespace System.Windows.Documents;

/// <summary>Splits a flow document into pages: it lays the document out in one column, cuts it into the columns of the pages and shows each column as a clipped view.</summary>
internal sealed partial class FlowDocumentPaginator : DynamicDocumentPaginator
{
    /// <summary>The page width used until a size is assigned.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The page height used until a size is assigned.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>The name of the template part that hosts the document.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The template of the editor that shows a column: its background around the document, without a border, an inset or scroll bars.</summary>
    private static readonly ControlTemplate HostTemplate = CreateHostTemplate();

    /// <summary>The text options that a document inherits from its viewer and that its columns are measured and drawn with.</summary>
    private static readonly DependencyProperty[] InheritedTextOptions =
    [
        TextOptions.TextFormattingModeProperty,
        NumberSubstitution.CultureSourceProperty,
        NumberSubstitution.CultureOverrideProperty,
        NumberSubstitution.SubstitutionProperty,
        FrameworkContentElement.LanguageProperty,
        FlowDocument.LineHeightProperty,
        FlowDocument.LineStackingStrategyProperty,
    ];

    /// <summary>Stores the document that is paginated.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores the columns that the document was cut into.</summary>
    private List<FlowSlab> _slabs = [];

    /// <summary>Stores which columns belong to which page.</summary>
    private List<PageRange> _pages = [];

    /// <summary>Collects unpublished page ranges until the final column has been grouped.</summary>
    private List<PageRange> _pendingPages = [];

    /// <summary>The next column to group, or minus one while layout and planning are incomplete.</summary>
    private int _groupedSlabs = -1;

    /// <summary>Stores the size the viewer offers to a page.</summary>
    private Size _pageSize = new(DefaultPageWidth, DefaultPageHeight);

    /// <summary>Stores the document revision the pages were computed for.</summary>
    private long _paginatedRevision = -1;

    /// <summary>Stores the page properties of the document the pages were computed for.</summary>
    private FlowPageKey _paginatedKey;

    /// <summary>Stores the size of the pages, after the page properties of the document were applied.</summary>
    private Size _actualSize;

    /// <summary>Stores the margin of the pages.</summary>
    private Thickness _margin;

    /// <summary>Stores the columns of a page.</summary>
    private FlowColumnLayout _columns;

    /// <summary>Stores the height of the area of a page that holds columns.</summary>
    private double _contentHeight;

    /// <summary>Stores the height of the document laid out in one column.</summary>
    private double _documentHeight;

    /// <summary>Stores the vertical places that the last pagination found for figures, or null when no figure needs one.</summary>
    private FlowFigureHints? _hints;

    /// <summary>Stores the pagination that was started and is not complete yet.</summary>
    private FlowPaginationRun? _run;

    /// <summary>Stores the editor that laid out the document for the last pagination; the columns of the pages show its layout.</summary>
    private RichTextBox? _layoutHost;

    /// <summary>Stores whether the columns show the layout of the editor of the last pagination, which is not so when embedded user interface elements need an editor for each column.</summary>
    private bool _sharesLayout;

    /// <summary>Stores the figures of the document, whose columns are not clipped at the sides because a figure can reach past its column.</summary>
    private List<FlowFigureInfo>? _figures;

    /// <summary>Stores what the pagination of the next revision continues from, or null when the last pagination cannot be continued from.</summary>
    private FlowPaginationBaseline? _baseline;

    /// <summary>Stores the number of top level blocks that the last pagination did not lay out again.</summary>
    private int _reusedBlocks;

    /// <summary>Stores the number of columns that the last pagination did not plan again.</summary>
    private int _reusedBands;

    /// <summary>Stores the zero based number of the first page that the last pagination computed again.</summary>
    private int _firstChangedPage;

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentPaginator"/> class.</summary>
    /// <param name="document">The document to paginate.</param>
    internal FlowDocumentPaginator(FlowDocument document)
    {
        _document = document;
        _document.Changed += OnDocumentChanged;
        _document.PresentationChanged += OnDocumentChanged;
    }

    /// <summary>
    /// Gets a value indicating whether the page count is final: as when WPF's break record table is clean, only while the last complete pagination is the one
    /// of the document and the page size of now.
    /// </summary>
    public override bool IsPageCountValid =>
        _pages.Count > 0 && _paginatedRevision == _document.Revision && _actualSize == ComputePageSize() && _paginatedKey == FlowPageKey.Read(_document);

    /// <inheritdoc/>
    public override int PageCount
    {
        get
        {
            Paginate();
            return _pages.Count;
        }
    }

    /// <inheritdoc/>
    public override Size PageSize
    {
        get => _pageSize;
        set
        {
            SetPageSize(value);
        }
    }

    /// <inheritdoc/>
    public override IDocumentPaginatorSource Source => _document;

    /// <summary>Gets the number of top level blocks that the last pagination did not lay out again because the blocks before the first change keep their layout.</summary>
    internal int ReusedBlocks => _reusedBlocks;

    /// <summary>Gets the number of columns that the last pagination did not plan again.</summary>
    internal int ReusedBands => _reusedBands;

    /// <summary>Gets the zero based number of the first page that the last pagination computed again; the pages before it are those of the pagination before.</summary>
    internal int FirstChangedPage => _firstChangedPage;

    /// <inheritdoc/>
    public override DocumentPage GetPage(int pageNumber)
    {
        Paginate();
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pageNumber, _pages.Count);
        return BuildPage(pageNumber);
    }

    /// <inheritdoc/>
    public override ContentPosition GetObjectPosition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value switch
        {
            TextPointer pointer => pointer,
            TextElement element => element.ContentStart,
            _ => throw new ArgumentException("The object is not part of the document.", nameof(value)),
        };
    }

    /// <inheritdoc/>
    public override int GetPageNumber(ContentPosition contentPosition)
    {
        ArgumentNullException.ThrowIfNull(contentPosition);
        if (contentPosition is not TextPointer pointer)
        {
            return 0;
        }

        Paginate();
        var offset = pointer.Utf16Offset;
        if (_figures is { } figures)
        {
            for (var index = 0; index < figures.Count; index++)
            {
                var figure = figures[index];
                var relative = offset - figure.AnchorOffset;
                if (relative >= figure.ClipStart && relative < figure.ClipEnd)
                {
                    // A complete paragraph covers its entire text range. A split paragraph
                    // only maps the lines that fit inside the figure's finite subpage.
                    var anchor = FlowFigurePlacement.FindBand(_slabs, figure.AnchorTop);
                    var last = FlowFigurePlacement.FindBand(_slabs, figure.LastLineTop);
                    if (anchor >= 0 && last > anchor && GetPageOfSlab(anchor) != GetPageOfSlab(last))
                    {
                        return -1;
                    }

                    break;
                }
            }
        }

        return GetPageOfSlab(FindPointerSlab(pointer, offset));
    }

    /// <inheritdoc/>
    public override ContentPosition GetPagePosition(DocumentPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page is FlowPage flowPage ? TextPointer.FromTextOffset(_document, flowPage.Start) : ContentPosition.Missing;
    }

    /// <inheritdoc/>
    public override void ComputePageCount() => Paginate();

    /// <summary>Creates a read-only editor that shows a document without its border.</summary>
    /// <param name="document">The independent document to show.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateHost(FlowDocument document)
    {
        var host = new RichTextBox { IsReadOnly = true, IsDocumentEnabled = true, RecordsHistory = false, Template = HostTemplate, Background = document.Background };
        host.Document = document;
        return host;
    }

    /// <summary>Creates the template of an editor that shows a column.</summary>
    /// <returns>The sealed template.</returns>
    private static ControlTemplate CreateHostTemplate()
    {
        var template = new ControlTemplate(typeof(RichTextBox)) { Factory = CreateHostTree };
        template.Seal();
        return template;
    }

    /// <summary>Creates the tree of the template of an editor that shows a column: one border with the background that hosts the document.</summary>
    /// <param name="owner">The editor.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateHostTree(Control owner)
    {
        var root = new Border { Name = ContentHostName };
        _ = root.SetTemplateBinding(Border.BackgroundProperty, new Binding { Source = owner, Path = new(Control.BackgroundProperty), Mode = BindingMode.OneWay });
        var names = new NameScope();
        NameScope.SetNameScope(root, names);
        names.RegisterName(ContentHostName, root);
        return root;
    }

    /// <summary>Stores the size the viewer offers: an unset side is the default page, and the pages are reported as changed only when the size of the pages changes.</summary>
    /// <param name="value">The size the viewer offers.</param>
    private void SetPageSize(Size value)
    {
        var newSize = new Size(double.IsNaN(value.Width) ? DefaultPageWidth : value.Width, double.IsNaN(value.Height) ? DefaultPageHeight : value.Height);
        if (_pageSize == newSize)
        {
            return;
        }

        var oldActual = ComputePageSize();
        _pageSize = newSize;

        // As WPF's break record table, the pages are reported as changed only when pages were formatted.
        if (oldActual == ComputePageSize() || _pages.Count == 0)
        {
            return;
        }

        ReportAllPages();
    }

    /// <summary>Discards the computed pages after the document changed, and repaginates in the background when someone listens.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        _paginatedRevision = -1;
        _run = null;
        ScheduleRefresh();
    }

    /// <summary>Resolves anchor ends and backward positions inside a run at a shared page boundary.</summary>
    /// <param name="pointer">The position in the document.</param>
    /// <param name="offset">Its text offset.</param>
    /// <returns>The column containing the position.</returns>
    private int FindPointerSlab(TextPointer pointer, int offset)
    {
        static bool IsAnchorEnd(TextPointer position, LogicalDirection direction) =>
            position.GetPointerContext(direction) == TextPointerContext.ElementEnd && position.GetAdjacentElement(direction) is AnchoredBlock;

        var slab = FindSlab(offset);
        return slab > 0 && _slabs[slab].TextStart == offset && _slabs[slab - 1].TextEnd == offset &&
            (IsAnchorEnd(pointer, LogicalDirection.Forward) || IsAnchorEnd(pointer, LogicalDirection.Backward) ||
             (pointer.LogicalDirection == LogicalDirection.Backward &&
              pointer.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.Text &&
              pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text))
            ? slab - 1
            : slab;
    }

    /// <summary>Finds the band that shows an offset: the last band that starts at or before it and does not leave it to another band.</summary>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>The index of the band, or -1 when no band starts at or before the offset.</returns>
    private int FindSlab(int offset)
    {
        var fallback = -1;
        for (var index = _slabs.Count - 1; index >= 0; index--)
        {
            var slab = _slabs[index];
            if (slab.TextStart > offset || slab.InHole(offset))
            {
                continue;
            }

            if (offset < slab.TextEnd)
            {
                return index;
            }

            if (fallback < 0)
            {
                fallback = index;
            }
        }

        return fallback;
    }

    /// <summary>Gets the page that holds a band.</summary>
    /// <param name="slab">The index of the band, or -1.</param>
    /// <returns>The zero based page number, or 0 for no band.</returns>
    private int GetPageOfSlab(int slab)
    {
        if (slab < 0 || slab >= _slabs.Count)
        {
            return 0;
        }

        var low = 0;
        var high = _pages.Count - 1;
        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            var range = _pages[middle];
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

    /// <summary>Gets the first UTF-16 offset of a page.</summary>
    /// <param name="pageNumber">The zero based number of the page.</param>
    /// <returns>The offset, or zero for a page without columns.</returns>
    private int GetPageStart(int pageNumber) => _pages[pageNumber].Count == 0 ? 0 : _slabs[_pages[pageNumber].First].TextStart;

    /// <summary>Computes the size of a page: the size of the document when it sets one, otherwise the size of the viewer within the limits of the document.</summary>
    /// <returns>The size of the page.</returns>
    private Size ComputePageSize()
    {
        var width = _document.PageWidth;
        if (double.IsNaN(width))
        {
            width = Math.Max(_document.MinPageWidth, Math.Min(_document.MaxPageWidth, _pageSize.Width));
        }

        var height = _document.PageHeight;
        if (double.IsNaN(height))
        {
            height = Math.Max(_document.MinPageHeight, Math.Min(_document.MaxPageHeight, _pageSize.Height));
        }

        return new(width, height);
    }

    /// <summary>Computes the pages when the document or the page size changed.</summary>
    private void Paginate() => _ = PaginateSlice(long.MaxValue);

    /// <summary>Does the work of the pagination for a time and publishes the pages when it is complete.</summary>
    /// <param name="deadline">The timestamp after which no further piece of work is started.</param>
    /// <returns>Whether the pages are computed.</returns>
    private bool PaginateSlice(long deadline)
    {
        if (StartRun() is not { } run)
        {
            return true;
        }

        if (_groupedSlabs < 0)
        {
            if (run.Step(deadline))
            {
                return false;
            }

            _groupedSlabs = 0;
            if (Stopwatch.GetTimestamp() >= deadline)
            {
                return false;
            }
        }

        if (!GroupPages(run, deadline))
        {
            return false;
        }

        Commit(run);
        return true;
    }

    /// <summary>Gets the pagination that computes the pages of the document and page size of now.</summary>
    /// <returns>The pagination, which continues one that was started before when it is still for the same document and page size, or null when the pages are computed.</returns>
    private FlowPaginationRun? StartRun()
    {
        var key = FlowPageKey.Read(_document);
        var actual = ComputePageSize();
        if (_paginatedRevision == _document.Revision && _actualSize == actual && _paginatedKey == key)
        {
            return null;
        }

        if (_run is not { } run || !run.Matches(_document.Revision, actual, key))
        {
            _pendingPages.Clear();
            _groupedSlabs = -1;
            run = CreateRun(actual, key);
            _run = run;
        }

        return run;
    }

    /// <summary>Creates the pagination of the document and page size of now, which continues the last pagination when the layout of both has the same inputs.</summary>
    /// <param name="actual">The size of the pages.</param>
    /// <param name="key">The page properties of the document.</param>
    /// <returns>The pagination.</returns>
    private FlowPaginationRun CreateRun(Size actual, in FlowPageKey key)
    {
        if (_baseline is null || !_paginatedKey.HasSameLayoutInputs(in key))
        {
            return new(_document, actual, key);
        }

        var unchanged = _paginatedRevision == _document.Revision && _paginatedKey == key;
        return new(_document, actual, key, _baseline, unchanged, _keptChangeCallback ??= BeforeKeptCopyChanges);
    }

    /// <summary>Takes what the pages of the last pagination need from the editor that laid them out, before a pagination changes the copy that the editor holds.</summary>
    private void BeforeKeptCopyChanges()
    {
        // A pagination that is not completed leaves nothing to continue from: the next one copies the document again.
        _baseline = null;
        _committedHostStale = true;
        if (_layoutHost is not { } host || _pages.Count == 0 || !HasPagesChangedHandlers || HasKeptPrintsFromStart())
        {
            return;
        }

        // The pages that changed are told from the hashes of the pages as they were, which the layout of the editor no longer describes once its copy changed.
        _printed = host.ComputeBandFingerprints(CollectionsMarshal.AsSpan(_slabs), 0);
        _printedFrom = 0;
    }

    /// <summary>Checks whether the hashes of the columns of the last pagination are kept for every column.</summary>
    /// <returns>Whether the kept hashes start at the first column and cover every column.</returns>
    private bool HasKeptPrintsFromStart() => _printed is { } kept && _printedFrom == 0 && kept.Length == _slabs.Count;

    /// <summary>Publishes the pages that a complete pagination computed.</summary>
    /// <param name="run">The pagination.</param>
    private void Commit(FlowPaginationRun run)
    {
        var hadPages = _pages.Count > 0 && HasPagesChangedHandlers;
        var earlier = hadPages ? CaptureEarlierPages(run) : null;
        _run = null;
        _slabs = run.Slabs;
        (_pages, _pendingPages) = (_pendingPages, _pages);
        _paginatedRevision = run.Revision;
        _paginatedKey = run.Key;
        _actualSize = run.ActualSize;
        _margin = run.Margin;
        _columns = run.Columns;
        _contentHeight = run.ContentHeight;
        _documentHeight = run.DocumentHeight;
        _hints = run.Hints;
        _layoutHost = run.LayoutHost;
        _committedHostStale = false;
        _sharesLayout = run.SharesLayout;
        _figures = run.Figures;
        _baseline = run.Result;
        _reusedBlocks = run.ReusedBlocks;
        _reusedBands = run.ReusedBands;
        _firstChangedPage = GetPageOfSlab(Math.Min(_reusedBands, _slabs.Count - 1));
        ReportChangedPages(run, earlier, hadPages);
        OnPaginationCompleted(EventArgs.Empty);
    }

    /// <summary>Gets the page that the editors of the columns lay the document out for.</summary>
    /// <returns>The page.</returns>
    private FlowPageContext GetPageContext() => new(_actualSize.Width, _actualSize.Height, _margin, _columns.Count, _columns.ColumnWidth, _columns.Gap) { Hints = _hints, IsPaged = true };

    /// <summary>Resumes the final pass over columns without exposing an incomplete page map.</summary>
    /// <param name="run">The completed column plan.</param>
    /// <param name="deadline">The timestamp after which no further column is grouped.</param>
    /// <returns>Whether the ranges are ready for publication.</returns>
    private bool GroupPages(FlowPaginationRun run, long deadline)
    {
        var slabs = run.Slabs;
        if (slabs.Count == 0)
        {
            _pendingPages.Add(new(0, 0));
            return true;
        }

        var first = _pendingPages.Count == 0 ? 0 : _pendingPages[^1].First + _pendingPages[^1].Count;
        while (_groupedSlabs < slabs.Count)
        {
            var index = _groupedSlabs++;
            var count = _groupedSlabs - first;
            if (count == run.Columns.Count || slabs[index].EndedBy == FlowBreakKind.Page || _groupedSlabs == slabs.Count)
            {
                _pendingPages.Add(new(first, count));
                first = _groupedSlabs;
            }

            if (_groupedSlabs < slabs.Count && deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Which columns belong to a page.</summary>
    /// <param name="First">The index of the first column.</param>
    /// <param name="Count">The number of columns.</param>
    private readonly record struct PageRange(int First, int Count);
}
