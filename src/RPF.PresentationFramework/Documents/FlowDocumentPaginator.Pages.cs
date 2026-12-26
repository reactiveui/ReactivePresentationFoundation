// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace System.Windows.Documents;

/// <content>Builds the visual of a page.</content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>The divisor that places a rule in the middle of a gap.</summary>
    private const double HalfGap = 2;

    /// <summary>Builds the visual of a page: a canvas with the background of the document, one clipped view of the laid out document for each column and the rules between the columns.</summary>
    /// <param name="pageNumber">The zero based number of the page.</param>
    /// <returns>The page.</returns>
    private FlowPage BuildPage(int pageNumber)
    {
        var range = _pages[pageNumber];
        var root = new Canvas { Width = _actualSize.Width, Height = _actualSize.Height, Background = _document.Background };
        var hosts = new List<RichTextBox>(range.Count);
        for (var index = 0; index < range.Count; index++)
        {
            var slab = _slabs[range.First + index];
            _ = root.Children.Add(CreateColumn(in slab, index, hosts));
        }

        AddRules(root);
        var size = _actualSize;
        root.Measure(size);
        root.Arrange(new(default, size));
        var content = new Rect(_margin.Left, _margin.Top, Math.Max(1, size.Width - _margin.Left - _margin.Right), _contentHeight);
        return new(root, size, new(default, size), content, GetPageStart(pageNumber), hosts);
    }

    /// <summary>Creates the view of one column: the whole document laid out in the width of the column, moved up so that the band of the column is at the top, clipped to the band.</summary>
    /// <param name="slab">The band of the document the column shows.</param>
    /// <param name="index">The index of the column on its page.</param>
    /// <param name="hosts">Receives the text box of the column.</param>
    /// <returns>The view.</returns>
    private Canvas CreateColumn(in FlowSlab slab, int index, List<RichTextBox> hosts)
    {
        var host = CreateColumnHost(in slab);
        hosts.Add(host);
        host.Width = _columns.ColumnWidth;
        host.Height = _documentHeight;
        host.HighlightContainer = _document.TextContainer;
        host.HighlightRangeStart = slab.TextStart;
        host.HighlightRangeEnd = slab.TextEnd;
        host.PageSelection = _document.PageSelection;
        host.SelectionEnabled = false;
        host.Focusable = false;
        Canvas.SetTop(host, -slab.Top);
        var column = new Canvas { Width = _columns.ColumnWidth, Height = Math.Max(1, slab.Height) };
        var left = _margin.Left + _columns.GetLeft(index);
        if (_figures is not null)
        {
            // A figure can be wider than its column and reach into the neighbouring columns and the margin; the text never does.
            column.Clip = new RectangleGeometry(new(-left, 0, _actualSize.Width, column.Height));
        }
        else
        {
            column.ClipToBounds = true;
        }

        _ = column.Children.Add(host);
        Canvas.SetLeft(column, left);
        Canvas.SetTop(column, _margin.Top);
        return column;
    }

    /// <summary>Adds the rule between every two columns of the page: a line in the middle of the gap, as high as the area of the columns (SectionVisual.DrawColumnRules).</summary>
    /// <param name="root">The page.</param>
    private void AddRules(Canvas root)
    {
        var brush = _document.ColumnRuleBrush;
        var width = _document.ColumnRuleWidth;
        if (brush is null || width <= 0)
        {
            return;
        }

        for (var column = 1; column < _columns.Count; column++)
        {
            var x = _margin.Left + _columns.GetLeft(column) - (_columns.Gap / HalfGap);
            _ = root.Children.Add(new Line { X1 = x, Y1 = _margin.Top, X2 = x, Y2 = _margin.Top + _contentHeight, Stroke = brush, StrokeThickness = width });
        }
    }

    /// <summary>Represents one page cut from the document.</summary>
    private sealed class FlowPage : DocumentPage
    {
        /// <summary>The views of the columns, which hold the user interface elements of the block containers while the page is shown.</summary>
        private readonly List<RichTextBox> _hosts;

        /// <summary>Initializes a new instance of the <see cref="FlowPage"/> class.</summary>
        /// <param name="visual">The page content.</param>
        /// <param name="pageSize">The size of the page.</param>
        /// <param name="bleedBox">The bleed box.</param>
        /// <param name="contentBox">The content box.</param>
        /// <param name="start">The first UTF-16 offset of the page.</param>
        /// <param name="hosts">The views of the columns.</param>
        internal FlowPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox, int start, List<RichTextBox> hosts)
            : base(visual, pageSize, bleedBox, contentBox)
        {
            Start = start;
            _hosts = hosts;
        }

        /// <summary>Gets the first UTF-16 offset of the page.</summary>
        internal int Start { get; }

        /// <inheritdoc/>
        public override void Dispose()
        {
            for (var index = 0; index < _hosts.Count; index++)
            {
                _hosts[index].ReleasePageElements();
            }

            base.Dispose();
        }
    }
}
