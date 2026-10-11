// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>A document of three equal blank pages, which a paged viewer shows without text layout.</summary>
internal sealed class PagedTestDocument : IDocumentPaginatorSource
{
    /// <summary>The number of pages.</summary>
    internal const int PageTotal = 3;

    /// <summary>The number of paragraphs of the flow document.</summary>
    private const int ParagraphTotal = 120;

    /// <summary>The font size, which is the height of a line with the test text measurer.</summary>
    private const double LineHeight = 10;

    /// <summary>A column width that is wider than a page, which keeps the document in one column.</summary>
    private const double SingleColumnWidth = 5000;

    /// <summary>Stores the paginator.</summary>
    private Paginator? _paginator;

    /// <inheritdoc/>
    public DocumentPaginator DocumentPaginator => _paginator ??= new(this);

    /// <summary>Creates a flow document of many one line paragraphs, which fills several pages of a viewer.</summary>
    /// <returns>The document.</returns>
    internal static FlowDocument CreateFlowDocument()
    {
        var document = new FlowDocument { FontSize = LineHeight, ColumnWidth = SingleColumnWidth };
        for (var index = 0; index < ParagraphTotal; index++)
        {
            document.Blocks.Add(new Paragraph(new Run("line")) { Margin = new(0) });
        }

        return document;
    }

    /// <summary>A paginator of equal pages.</summary>
    /// <param name="source">The document.</param>
    private sealed class Paginator(IDocumentPaginatorSource source) : DynamicDocumentPaginator
    {
        /// <summary>The width of a page.</summary>
        private const double Width = 200;

        /// <summary>The height of a page.</summary>
        private const double Height = 100;

        /// <inheritdoc/>
        public override bool IsPageCountValid => true;

        /// <inheritdoc/>
        public override int PageCount => PageTotal;

        /// <inheritdoc/>
        public override Size PageSize { get; set; } = new(Width, Height);

        /// <inheritdoc/>
        public override IDocumentPaginatorSource Source => source;

        /// <inheritdoc/>
        public override ContentPosition GetObjectPosition(object value) => ContentPosition.Missing;

        /// <inheritdoc/>
        public override int GetPageNumber(ContentPosition contentPosition) => 0;

        /// <inheritdoc/>
        public override ContentPosition GetPagePosition(DocumentPage page) => ContentPosition.Missing;

        /// <inheritdoc/>
        public override DocumentPage GetPage(int pageNumber)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(Brushes.White, null, new(0, 0, Width, Height));
            }

            return new(visual, new(Width, Height), new(0, 0, Width, Height), new(0, 0, Width, Height));
        }
    }
}
#endif
