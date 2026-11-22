// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace System.Windows.Documents;

/// <summary>Splits a flow document into pages by laying it out in a measuring host and cutting it at line boundaries.</summary>
internal sealed class FlowDocumentPaginator : DynamicDocumentPaginator
{
    /// <summary>The page width used until a size is assigned.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The page height used until a size is assigned.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>The inset the hosting editor leaves around its text.</summary>
    private const double HostInset = 4;

    /// <summary>The inset the hosting editor leaves on both sides of its text.</summary>
    private const double TotalInset = HostInset * 2;

    /// <summary>The name of the template part that hosts the document.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The template of the editor that shows a page: its background around the inset document, without a border or scroll bars.</summary>
    private static readonly ControlTemplate HostTemplate = CreateHostTemplate();

    /// <summary>Stores the document that is paginated.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores the UTF-16 offset at which each page starts.</summary>
    private readonly List<int> _starts = [];

    /// <summary>Stores the size of each page.</summary>
    private Size _pageSize = new(DefaultPageWidth, DefaultPageHeight);

    /// <summary>Stores the document revision the pages were computed for.</summary>
    private long _paginatedRevision = -1;

    /// <summary>Stores the page size the pages were computed for.</summary>
    private Size _paginatedSize;

    /// <summary>Stores the length of the paginated text.</summary>
    private int _textLength;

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
            return _starts.Count;
        }
    }

    /// <inheritdoc/>
    public override Size PageSize
    {
        get => _pageSize;
        set
        {
            if (_pageSize == value)
            {
                return;
            }

            _pageSize = value;
            OnPagesChanged(new(0, int.MaxValue));
        }
    }

    /// <inheritdoc/>
    public override IDocumentPaginatorSource Source => _document;

    /// <inheritdoc/>
    public override DocumentPage GetPage(int pageNumber)
    {
        Paginate();
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pageNumber, _starts.Count);
        var start = _starts[pageNumber];
        var end = pageNumber + 1 < _starts.Count ? _starts[pageNumber + 1] : _textLength;
        var host = CreateHost(_document.ExtractRange(start, end - start));
        host.HighlightContainer = _document.TextContainer;
        host.HighlightOffset = -start;
        var padding = ResolvePadding();
        var content = new Size(Math.Max(0, _pageSize.Width - padding.Left - padding.Right), Math.Max(0, _pageSize.Height - padding.Top - padding.Bottom));
        host.Measure(content);
        host.Arrange(new(default, content));
        return new FlowPage(host, _pageSize, new(default, _pageSize), new(padding.Left, padding.Top, content.Width, content.Height), start);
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
        while (page + 1 < _starts.Count && _starts[page + 1] <= offset)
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

    /// <summary>Creates the template of an editor that shows a page.</summary>
    /// <returns>The sealed template.</returns>
    private static ControlTemplate CreateHostTemplate()
    {
        var template = new ControlTemplate(typeof(RichTextBox)) { Factory = CreateHostTree };
        template.Seal();
        return template;
    }

    /// <summary>Creates the tree of the template of an editor that shows a page: one border with the background and the inset that hosts the document.</summary>
    /// <param name="owner">The editor.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateHostTree(Control owner)
    {
        var root = new Border { Name = ContentHostName, Padding = new(HostInset) };
        _ = root.SetTemplateBinding(Border.BackgroundProperty, new Binding { Source = owner, Path = new(Control.BackgroundProperty), Mode = BindingMode.OneWay });
        var names = new NameScope();
        NameScope.SetNameScope(root, names);
        names.RegisterName(ContentHostName, root);
        return root;
    }

    /// <summary>Resolves the padding of the page, treating automatic sides as zero.</summary>
    /// <returns>The padding.</returns>
    private Thickness ResolvePadding()
    {
        var padding = _document.PagePadding;
        return new(
            double.IsNaN(padding.Left) ? 0 : padding.Left,
            double.IsNaN(padding.Top) ? 0 : padding.Top,
            double.IsNaN(padding.Right) ? 0 : padding.Right,
            double.IsNaN(padding.Bottom) ? 0 : padding.Bottom);
    }

    /// <summary>Discards the computed pages after the document changed.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        _paginatedRevision = -1;
        OnPagesChanged(new(0, int.MaxValue));
    }

    /// <summary>Computes the page starts when the document or page size changed.</summary>
    private void Paginate()
    {
        if (_paginatedRevision == _document.Revision && _paginatedSize == _pageSize)
        {
            return;
        }

        _starts.Clear();
        _starts.Add(0);
        _textLength = _document.PlainText.Length;
        _paginatedRevision = _document.Revision;
        _paginatedSize = _pageSize;
        if (_textLength > 0)
        {
            FindBreaks();
        }

        OnPaginationCompleted(EventArgs.Empty);
    }

    /// <summary>Finds the page starts by laying out the whole document at the width of a page.</summary>
    private void FindBreaks()
    {
        var padding = ResolvePadding();
        var width = Math.Max(1, _pageSize.Width - padding.Left - padding.Right);
        var height = Math.Max(1, _pageSize.Height - padding.Top - padding.Bottom);
        var host = CreateHost(_document.Clone());
        host.Measure(new(width, double.PositiveInfinity));
        host.Arrange(new(default, new Size(width, Math.Max(height, host.DesiredSize.Height))));
        var start = 0;
        while (true)
        {
            var end = FindPageEnd(host, start, height - TotalInset);
            if (end >= _textLength)
            {
                return;
            }

            _starts.Add(end);
            start = end;
        }
    }

    /// <summary>Finds the first offset that does not fit on the page that begins at an offset.</summary>
    /// <param name="host">The laid out document.</param>
    /// <param name="start">The first offset of the page.</param>
    /// <param name="available">The height available to text.</param>
    /// <returns>The first offset of the next page, or the text length when the page is the last.</returns>
    private int FindPageEnd(RichTextBox host, int start, double available)
    {
        var limit = host.GetCharacterRect(start).Top + available;
        var low = start + 1;
        var high = _textLength;
        if (host.GetCharacterRect(high - 1).Bottom <= limit)
        {
            return _textLength;
        }

        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            if (host.GetCharacterRect(middle - 1).Bottom <= limit)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return Math.Min(Math.Max(low - 1, start + 1), _textLength);
    }

    /// <summary>Represents one page cut from the document.</summary>
    private sealed class FlowPage : DocumentPage
    {
        /// <summary>Initializes a new instance of the <see cref="FlowPage"/> class.</summary>
        /// <param name="visual">The page content.</param>
        /// <param name="pageSize">The size of the page.</param>
        /// <param name="bleedBox">The bleed box.</param>
        /// <param name="contentBox">The content box.</param>
        /// <param name="start">The first UTF-16 offset of the page.</param>
        internal FlowPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox, int start)
            : base(visual, pageSize, bleedBox, contentBox) => Start = start;

        /// <summary>Gets the first UTF-16 offset of the page.</summary>
        internal int Start { get; }
    }
}
