// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Shapes;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Creates paginators and reads their pages for the tests of page geometry, breaks, columns, floaters and figures; it uses the public surface only.</summary>
internal static class FlowPageTestSupport
{
    /// <summary>The number of characters of a line that is one hundred pixels wide with the fixed font.</summary>
    internal const int CharactersPerHundred = 10;

    /// <summary>The width of the pages of most tests: ten characters per line.</summary>
    internal const double HundredWide = 100;

    /// <summary>The height of a page with four lines.</summary>
    internal const double FourLinePage = 56;

    /// <summary>Gets the paginator of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    internal static DocumentPaginator PaginatorOf(FlowDocument document) => ((IDocumentPaginatorSource)document).DocumentPaginator;

    /// <summary>Gets the paginator of a document that has no page padding unless it sets one, and the given page size.</summary>
    /// <param name="document">The document.</param>
    /// <param name="width">The width the viewer offers.</param>
    /// <param name="height">The height the viewer offers.</param>
    /// <returns>The paginator.</returns>
    internal static DocumentPaginator Paginate(FlowDocument document, double width, double height)
    {
        if (double.IsNaN(document.PagePadding.Left))
        {
            document.PagePadding = default;
        }

        var paginator = PaginatorOf(document);
        paginator.PageSize = new(width, height);
        return paginator;
    }

    /// <summary>Makes a text of lines: the first line is made of the letter a, the second of b and so on; a line is ten characters, so it fills a page that is one hundred pixels wide.</summary>
    /// <param name="lines">The number of lines.</param>
    /// <param name="first">The letter of the first line.</param>
    /// <returns>The text.</returns>
    internal static string Lines(int lines, char first = 'a')
    {
        var builder = new System.Text.StringBuilder();
        for (var line = 0; line < lines; line++)
        {
            _ = builder.Append((char)(first + line), CharactersPerHundred);
        }

        return builder.ToString();
    }

    /// <summary>Makes a paragraph of lines of a hundred pixels width.</summary>
    /// <param name="lines">The number of lines.</param>
    /// <param name="first">The letter of the first line.</param>
    /// <returns>The paragraph.</returns>
    internal static Paragraph LinesParagraph(int lines, char first = 'a') => TextParagraph(Lines(lines, first));

    /// <summary>Gets a paragraph of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The zero based index of the paragraph among the blocks.</param>
    /// <returns>The paragraph.</returns>
    internal static Paragraph ParagraphAt(FlowDocument document, int index)
    {
        var current = 0;
        foreach (var block in document.Blocks)
        {
            if (current == index)
            {
                return (Paragraph)block;
            }

            current++;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Gets the clipped views of the columns of a page.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The column views in order.</returns>
    internal static List<Canvas> ColumnsOf(DocumentPage page)
    {
        var columns = new List<Canvas>();
        foreach (var child in ((Canvas)page.Visual).Children)
        {
            if (child is Canvas column)
            {
                columns.Add(column);
            }
        }

        return columns;
    }

    /// <summary>Gets the rules between the columns of a page.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The lines.</returns>
    internal static List<Line> RulesOf(DocumentPage page)
    {
        var rules = new List<Line>();
        foreach (var child in ((Canvas)page.Visual).Children)
        {
            if (child is Line line)
            {
                rules.Add(line);
            }
        }

        return rules;
    }

    /// <summary>Gets the editor that lays out the document inside a column view.</summary>
    /// <param name="column">The column view.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox HostOf(Canvas column) => (RichTextBox)column.Children[0];

    /// <summary>Gets the text a column view shows: the characters whose rectangles lie inside the band of the document that the column displays.</summary>
    /// <param name="column">The column view.</param>
    /// <returns>The text without paragraph breaks.</returns>
    internal static string ColumnText(Canvas column)
    {
        var host = HostOf(column);
        var text = EditorAligned(new TextRange(host.Document.ContentStart, host.Document.ContentEnd).Text);
        var top = -Canvas.GetTop(host);
        var bottom = top + column.Height;
        var builder = new System.Text.StringBuilder();
        for (var index = 0; index < text.Length; index++)
        {
            var rect = host.GetCharacterRect(index);
            if (rect.Y >= top - Tolerance && rect.Bottom <= bottom + Tolerance && text[index] is not ('\r' or '\n'))
            {
                _ = builder.Append(text[index]);
            }
        }

        return builder.ToString();
    }

    /// <summary>Gets the text of a page: the text of its columns in order.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="number">The zero based number of the page.</param>
    /// <returns>The text without paragraph breaks.</returns>
    internal static string PageText(DocumentPaginator paginator, int number)
    {
        using var page = paginator.GetPage(number);
        var builder = new System.Text.StringBuilder();
        foreach (var column in ColumnsOf(page))
        {
            _ = builder.Append(ColumnText(column));
        }

        return builder.ToString();
    }

    /// <summary>Aligns the text of a range with the positions of the editor, which counts one position for a block container.</summary>
    /// <param name="text">The text of the document, where a block container is a space and a paragraph break.</param>
    /// <returns>The text with one character for each container.</returns>
    private static string EditorAligned(string text)
    {
        var start = text.StartsWith(" \r\n", StringComparison.Ordinal) ? $" {text[" \r\n".Length..]}" : text;
        return start.Replace("\r\n \r\n", "\r\n ", StringComparison.Ordinal);
    }
}
