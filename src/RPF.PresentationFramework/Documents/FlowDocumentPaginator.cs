// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/FlowDocumentPaginator.cs.
using System.Windows.Data;

namespace System.Windows.Documents;

/// <summary>Splits a flow document into pages: it lays the document out in one column, cuts it into the columns of the pages and shows each column as a clipped view.</summary>
internal sealed partial class FlowDocumentPaginator : DynamicDocumentPaginator
{
    /// <summary>The page width used until a size is assigned.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The page height used until a size is assigned.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>The share of the width that a page margin adjustment gives back to avoid a column that is one pixel too narrow (FlowDocumentPage.FormatFinite).</summary>
    private const double MarginAdjustmentDrift = 100;

    /// <summary>The number of times the layout is repeated at most to find the vertical place of figures.</summary>
    private const int MaxFigurePasses = 3;

    /// <summary>The name of the template part that hosts the document.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The template of the editor that shows a column: its background around the document, without a border, an inset or scroll bars.</summary>
    private static readonly ControlTemplate HostTemplate = CreateHostTemplate();

    /// <summary>Stores the document that is paginated.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores the columns that the document was cut into.</summary>
    private readonly List<FlowSlab> _slabs = [];

    /// <summary>Stores which columns belong to which page.</summary>
    private readonly List<PageRange> _pages = [];

    /// <summary>Stores the size the viewer offers to a page.</summary>
    private Size _pageSize = new(DefaultPageWidth, DefaultPageHeight);

    /// <summary>Stores the document revision the pages were computed for.</summary>
    private long _paginatedRevision = -1;

    /// <summary>Stores the page properties of the document the pages were computed for.</summary>
    private PageKey _paginatedKey;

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

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentPaginator"/> class.</summary>
    /// <param name="document">The document to paginate.</param>
    internal FlowDocumentPaginator(FlowDocument document)
    {
        _document = document;
        _document.Changed += OnDocumentChanged;
        _document.PresentationChanged += OnDocumentChanged;
    }

    /// <inheritdoc/>
    public override bool IsPageCountValid => true;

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
        var page = 0;
        while (page + 1 < _pages.Count && GetPageStart(page + 1) <= offset)
        {
            page++;
        }

        return page;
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
        var host = new RichTextBox { IsReadOnly = true, IsDocumentEnabled = true, Template = HostTemplate, Background = document.Background };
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
        if (oldActual == ComputePageSize())
        {
            return;
        }

        OnPagesChanged(new(0, int.MaxValue));
    }

    /// <summary>Discards the computed pages after the document changed.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        _paginatedRevision = -1;
        OnPagesChanged(new(0, int.MaxValue));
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

    /// <summary>Reads the properties of the document that decide the size, margin and columns of its pages.</summary>
    /// <returns>The properties.</returns>
    private PageKey GetKey() => new(
        _document.PageWidth,
        _document.PageHeight,
        _document.MinPageWidth,
        _document.MaxPageWidth,
        _document.MinPageHeight,
        _document.MaxPageHeight,
        _document.PagePadding,
        _document.ColumnWidth,
        _document.ColumnGap,
        _document.IsColumnWidthFlexible,
        _document.LineHeight,
        _document.FontSize);

    /// <summary>Computes the pages when the document or the page size changed.</summary>
    private void Paginate()
    {
        var key = GetKey();
        var actual = ComputePageSize();
        if (_paginatedRevision == _document.Revision && _actualSize == actual && _paginatedKey == key)
        {
            return;
        }

        _slabs.Clear();
        _pages.Clear();
        _paginatedRevision = _document.Revision;
        _paginatedKey = key;
        _actualSize = actual;
        ResolveGeometry();
        if (_document.PlainText.Length > 0)
        {
            FindColumns();
        }

        GroupPages();
        OnPaginationCompleted(EventArgs.Empty);
    }

    /// <summary>Resolves the margin of the pages and their columns.</summary>
    private void ResolveGeometry()
    {
        var margin = _document.ComputePageMargin();
        var width = Math.Max(1, _actualSize.Width - margin.Left - margin.Right);
        var adjustment = FlowColumnLayout.GetMarginAdjustment(_document, width);
        if (adjustment > 0)
        {
            margin = new(margin.Left, margin.Top, margin.Right + adjustment - (adjustment / MarginAdjustmentDrift), margin.Bottom);
            width = Math.Max(1, _actualSize.Width - margin.Left - margin.Right);
        }

        _margin = margin;
        _contentHeight = Math.Max(1, _actualSize.Height - margin.Top - margin.Bottom);
        _columns = FlowColumnLayout.Resolve(_document, width);
    }

    /// <summary>Lays the whole document out in the width of one column and cuts it into columns.</summary>
    private void FindColumns()
    {
        _hints = null;
        var model = LayoutDocument();
        var slabs = FlowPaginationPlanner.Plan(model, _contentHeight);
        for (var pass = 0; pass < MaxFigurePasses && model.Figures.Count > 0; pass++)
        {
            if (FlowFigurePlacement.ComputeHints(model.Figures, slabs, GetPageContext()) is not { } next || next.IsSameAs(_hints))
            {
                break;
            }

            _hints = next;
            model = LayoutDocument();
            slabs = FlowPaginationPlanner.Plan(model, _contentHeight);
        }

        _slabs.AddRange(slabs);
    }

    /// <summary>Lays the whole document out in the width of one column with the figure places found so far.</summary>
    /// <returns>The laid out document.</returns>
    private FlowPaginationModel LayoutDocument()
    {
        var width = _columns.ColumnWidth;
        var host = CreateDocumentHost();
        host.PageContext = GetPageContext();
        host.Measure(new(width, double.PositiveInfinity));
        host.Arrange(new(0, 0, width, Math.Max(1, host.DesiredSize.Height)));
        var model = host.BuildPaginationModel(width);
        _documentHeight = Math.Max(1, Math.Max(model.Height, host.DesiredSize.Height));
        return model;
    }

    /// <summary>Gets the page that the editors of the columns lay the document out for.</summary>
    /// <returns>The page.</returns>
    private FlowPageContext GetPageContext() => new(_actualSize.Width, _actualSize.Height, _margin, _columns.Count, _columns.ColumnWidth, _columns.Gap) { Hints = _hints };

    /// <summary>Puts the columns on pages: a page holds as many columns as fit next to each other, and a forced page break ends a page early.</summary>
    private void GroupPages()
    {
        var first = 0;
        var inPage = 0;
        for (var index = 0; index < _slabs.Count; index++)
        {
            inPage++;
            var endsPage = inPage == _columns.Count || _slabs[index].EndedBy == FlowBreakKind.Page || index == _slabs.Count - 1;
            if (!endsPage)
            {
                continue;
            }

            _pages.Add(new(first, inPage));
            first = index + 1;
            inPage = 0;
        }

        if (_pages.Count != 0)
        {
            return;
        }

        _pages.Add(new(0, 0));
    }

    /// <summary>The properties of the document that decide the size, margin and columns of its pages.</summary>
    /// <param name="Width">The page width.</param>
    /// <param name="Height">The page height.</param>
    /// <param name="MinWidth">The minimum page width.</param>
    /// <param name="MaxWidth">The maximum page width.</param>
    /// <param name="MinHeight">The minimum page height.</param>
    /// <param name="MaxHeight">The maximum page height.</param>
    /// <param name="Padding">The page padding.</param>
    /// <param name="ColumnWidth">The column width.</param>
    /// <param name="ColumnGap">The column gap.</param>
    /// <param name="IsFlexible">Whether columns are flexible.</param>
    /// <param name="LineHeight">The line height of the document.</param>
    /// <param name="FontSize">The font size of the document.</param>
    private readonly record struct PageKey(
        double Width,
        double Height,
        double MinWidth,
        double MaxWidth,
        double MinHeight,
        double MaxHeight,
        Thickness Padding,
        double ColumnWidth,
        double ColumnGap,
        bool IsFlexible,
        double LineHeight,
        double FontSize);

    /// <summary>Which columns belong to a page.</summary>
    /// <param name="First">The index of the first column.</param>
    /// <param name="Count">The number of columns.</param>
    private readonly record struct PageRange(int First, int Count);
}
