// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>Builds random flow documents that hold figures, block containers and inline containers, edits them at random and describes the pages of a paginator exactly.</summary>
internal static class FlowRandomElements
{
    /// <summary>The number of letters of the alphabet.</summary>
    private const int Alphabet = 26;

    /// <summary>The number of element blocks that a document starts with.</summary>
    private const int StartElements = 5;

    /// <summary>The chance, as one in this number, that an edit changes an element and not the text.</summary>
    private const int ElementEditChance = 3;

    /// <summary>The number of kinds of figures.</summary>
    private const int FigureKinds = 5;

    /// <summary>The width of the narrow figures.</summary>
    private const double NarrowFigure = 40;

    /// <summary>The width of the figures that reach past a column of two.</summary>
    private const double WideFigure = 150;

    /// <summary>The height of the figures that have a height.</summary>
    private const double FigureHeight = 28;

    /// <summary>The largest width of an element, in whole pixels.</summary>
    private const int MostElementWidth = 90;

    /// <summary>The smallest width of an element.</summary>
    private const int LeastElementWidth = 10;

    /// <summary>The largest height of an element, in whole pixels.</summary>
    private const int MostElementHeight = 40;

    /// <summary>The smallest height of an element.</summary>
    private const int LeastElementHeight = 8;

    /// <summary>The width of the elements inside lines of text.</summary>
    private const double InlineElementWidth = 14;

    /// <summary>The number of kinds of element edits.</summary>
    private const int ElementEdits = 4;

    /// <summary>The kind of figure that sits at the bottom of the content area.</summary>
    private const int ContentBottomKind = 2;

    /// <summary>The kind of figure that sits at the bottom of the page.</summary>
    private const int PageBottomKind = 3;

    /// <summary>The kind of element edit that inserts an element block.</summary>
    private const int InsertEdit = 0;

    /// <summary>The kind of element edit that removes an element block.</summary>
    private const int RemoveEdit = 1;

    /// <summary>The kind of element edit that changes an element.</summary>
    private const int ChangeEdit = 2;

    /// <summary>The most words of the texts of an inline paragraph, and the most letters of a word.</summary>
    private const int MostLetters = 8;

    /// <summary>The most letters of the text after an inline element.</summary>
    private const int MostTrailingLetters = 12;

    /// <summary>The most letters of the text inside a figure.</summary>
    private const int MostFigureLetters = 7;

    /// <summary>The fewest letters of the text after a figure.</summary>
    private const int LeastAfterFigure = 4;

    /// <summary>The most letters of the text after a figure.</summary>
    private const int MostAfterFigure = 30;

    /// <summary>The distance in the alphabet between the letter of a figure and the letter of the text after it.</summary>
    private const int LetterShift = 3;

    /// <summary>The tallest an inline element is, in whole pixels.</summary>
    private const int MostInlineHeight = 28;

    /// <summary>Creates a random document with elements.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="kinds">The kinds of elements that the document holds.</param>
    /// <param name="wide">Whether the page has two columns, which lets figures reach past a column.</param>
    /// <returns>The document.</returns>
    internal static FlowDocument Create(EditRandom random, FlowElementKinds kinds, bool wide)
    {
        var document = FlowRandomDocuments.Create(random);
        for (var index = 0; index < StartElements; index++)
        {
            document.Blocks.InsertBefore(BlockAt(document, random.Next(document.Blocks.Count)), RandomElementBlock(random, kinds, wide, index));
        }

        return document;
    }

    /// <summary>Applies one random edit: an edit of the text, or one of an element.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    /// <param name="kinds">The kinds of elements that the document holds.</param>
    /// <param name="wide">Whether the page has two columns.</param>
    /// <returns>The number of the kind of edit.</returns>
    internal static int Edit(FlowDocument document, EditRandom random, int serial, FlowElementKinds kinds, bool wide)
    {
        if (!random.Chance(ElementEditChance))
        {
            return FlowRandomDocuments.Edit(document, random, serial);
        }

        var kind = random.Next(ElementEdits);
        if (kind == InsertEdit)
        {
            document.Blocks.InsertBefore(BlockAt(document, random.Next(document.Blocks.Count)), RandomElementBlock(random, kinds, wide, serial));
        }
        else if (kind == RemoveEdit)
        {
            RemoveElementBlock(document, random);
        }
        else if (kind == ChangeEdit)
        {
            ChangeElement(document, random, wide);
        }
        else
        {
            document.Blocks.Add(RandomElementBlock(random, kinds, wide, serial));
        }

        return FlowRandomDocuments.EditKindCount + kind;
    }

    /// <summary>Describes the pages of a paginator exactly: the columns of the layout, the geometry of every column and the rectangle of every character it shows.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The description.</returns>
    internal static string Describe(DocumentPaginator paginator)
    {
        var count = paginator.PageCount;
        var builder = new StringBuilder();
        _ = builder.Append(count).Append('\n').Append(FlowInternals.DescribeColumns(paginator));
        for (var number = 0; number < count; number++)
        {
            using var page = paginator.GetPage(number);
            _ = builder.Append("page ").Append(number).Append(' ').Append(Format(page.Size.Width)).Append('x').Append(Format(page.Size.Height)).Append('\n');
            foreach (var column in ColumnsOf(page))
            {
                DescribeColumn(builder, column);
            }
        }

        return builder.ToString();
    }

    /// <summary>Describes one column of a page.</summary>
    /// <param name="builder">The builder that receives the description.</param>
    /// <param name="column">The column view.</param>
    private static void DescribeColumn(StringBuilder builder, Canvas column)
    {
        var host = HostOf(column);
        _ = builder.Append(Format(Canvas.GetLeft(column))).Append(' ')
            .Append(Format(Canvas.GetTop(column))).Append(' ')
            .Append(Format(column.Width)).Append(' ')
            .Append(Format(column.Height)).Append(' ')
            .Append(Format(Canvas.GetTop(host))).Append(' ')
            .Append('\n');
        var text = FlowInternals.GetPlainText(host.Document);
        var top = -Canvas.GetTop(host);
        var bottom = top + column.Height;
        for (var index = 0; index < text.Length; index++)
        {
            var rect = host.GetCharacterRect(index);
            if (rect.Y >= top - Tolerance && rect.Bottom <= bottom + Tolerance)
            {
                _ = builder.Append(text[index] is '\r' or '\n' ? ' ' : text[index]);
                _ = builder.Append(index).Append(':').Append(Format(rect.X)).Append(',').Append(Format(rect.Y)).Append(',')
                    .Append(Format(rect.Width)).Append(',').Append(Format(rect.Height)).Append(' ');
            }
        }

        _ = builder.Append('\n');
    }

    /// <summary>Formats a coordinate so that two equal coordinates have the same text.</summary>
    /// <param name="value">The coordinate.</param>
    /// <returns>The text.</returns>
    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Creates a random block that holds an element of one of the kinds.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="kinds">The kinds of elements.</param>
    /// <param name="wide">Whether the page has two columns.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The block.</returns>
    private static Block RandomElementBlock(EditRandom random, FlowElementKinds kinds, bool wide, int serial)
    {
        var available = new List<FlowElementKinds>();
        foreach (var kind in new[] { FlowElementKinds.Figures, FlowElementKinds.BlockContainers, FlowElementKinds.InlineContainers })
        {
            if ((kinds & kind) != 0)
            {
                available.Add(kind);
            }
        }

        var chosen = available[random.Next(available.Count)];
        return chosen switch
        {
            FlowElementKinds.Figures => RandomFigureParagraph(random, wide, serial),
            FlowElementKinds.BlockContainers => RandomBlockContainer(random),
            _ => RandomInlineParagraph(random, serial),
        };
    }

    /// <summary>Creates a block container with an element of a random size.</summary>
    /// <param name="random">The random numbers.</param>
    /// <returns>The block container.</returns>
    private static BlockUIContainer RandomBlockContainer(EditRandom random) => new(RandomChild(random)) { Margin = default };

    /// <summary>Creates an element of a random size.</summary>
    /// <param name="random">The random numbers.</param>
    /// <returns>The element.</returns>
    private static SizedChild RandomChild(EditRandom random) =>
        new(new(random.Next(LeastElementWidth, MostElementWidth), random.Next(LeastElementHeight, MostElementHeight)));

    /// <summary>Creates a paragraph with a text, an inline container and a text.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RandomInlineParagraph(EditRandom random, int serial)
    {
        var letter = (char)('a' + (serial % Alphabet));
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(new Run(new(letter, random.Next(1, MostLetters))));
        paragraph.Inlines.Add(new InlineUIContainer(new Border { Width = InlineElementWidth, Height = random.Next(LeastElementHeight, MostInlineHeight) }));
        paragraph.Inlines.Add(new Run(new((char)(letter + 1), random.Next(1, MostTrailingLetters))));
        return paragraph;
    }

    /// <summary>Creates a paragraph with a figure of a random kind and a text.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="wide">Whether the page has two columns.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RandomFigureParagraph(EditRandom random, bool wide, int serial)
    {
        var figure = new Figure { Margin = default, Padding = default };
        ApplyFigureKind(figure, random.Next(wide ? FigureKinds : FigureKinds - 1));
        figure.Blocks.Add(TextParagraph(new((char)('a' + (serial % Alphabet)), random.Next(1, MostFigureLetters))));
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run(new((char)('a' + ((serial + LetterShift) % Alphabet)), random.Next(LeastAfterFigure, MostAfterFigure))));
        return paragraph;
    }

    /// <summary>Gives a figure the shape of one of the kinds.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="kind">The kind.</param>
    private static void ApplyFigureKind(Figure figure, int kind)
    {
        figure.ClearValue(Figure.HeightProperty);
        figure.ClearValue(Figure.VerticalAnchorProperty);
        figure.ClearValue(Figure.HorizontalAnchorProperty);
        figure.ClearValue(Figure.CanDelayPlacementProperty);
        figure.ClearValue(Figure.WrapDirectionProperty);
        figure.Width = new(kind == FigureKinds - 1 ? WideFigure : NarrowFigure);
        if (kind == 0)
        {
            figure.HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft;
            return;
        }

        figure.Height = new(FigureHeight);
        if (kind == 1)
        {
            figure.VerticalAnchor = FigureVerticalAnchor.ParagraphTop;
            figure.CanDelayPlacement = true;
        }
        else if (kind == ContentBottomKind)
        {
            figure.VerticalAnchor = FigureVerticalAnchor.ContentBottom;
            figure.HorizontalAnchor = FigureHorizontalAnchor.ColumnRight;
        }
        else if (kind == PageBottomKind)
        {
            figure.VerticalAnchor = FigureVerticalAnchor.PageBottom;
            figure.CanDelayPlacement = true;
        }
        else
        {
            figure.HorizontalAnchor = FigureHorizontalAnchor.ContentLeft;
            figure.WrapDirection = WrapDirection.Both;
        }
    }

    /// <summary>Removes a random top level block that holds an element, when there is one and enough blocks remain.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    private static void RemoveElementBlock(FlowDocument document, EditRandom random)
    {
        var holders = new List<Block>();
        foreach (var block in document.Blocks)
        {
            if (HoldsElement(block))
            {
                holders.Add(block);
            }
        }

        if (holders.Count > 0 && document.Blocks.Count > StartElements)
        {
            _ = document.Blocks.Remove(holders[random.Next(holders.Count)]);
        }
    }

    /// <summary>Changes the size or the kind of a random element.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="wide">Whether the page has two columns.</param>
    private static void ChangeElement(FlowDocument document, EditRandom random, bool wide)
    {
        var holders = new List<Block>();
        foreach (var block in document.Blocks)
        {
            if (HoldsElement(block))
            {
                holders.Add(block);
            }
        }

        if (holders.Count == 0)
        {
            return;
        }

        var target = holders[random.Next(holders.Count)];
        if (target is BlockUIContainer container)
        {
            var replacement = RandomBlockContainer(random);
            document.Blocks.InsertBefore(container, replacement);
            _ = document.Blocks.Remove(container);
            return;
        }

        foreach (var inline in ((Paragraph)target).Inlines)
        {
            if (inline is Figure figure)
            {
                ApplyFigureKind(figure, random.Next(wide ? FigureKinds : FigureKinds - 1));
                return;
            }
        }
    }

    /// <summary>Checks whether a top level block holds a figure, a block container or an inline container.</summary>
    /// <param name="block">The block.</param>
    /// <returns>Whether it holds an element.</returns>
    private static bool HoldsElement(Block block)
    {
        if (block is BlockUIContainer)
        {
            return true;
        }

        if (block is not Paragraph paragraph)
        {
            return false;
        }

        foreach (var inline in paragraph.Inlines)
        {
            if (inline is Figure or InlineUIContainer)
            {
                return true;
            }
        }

        return false;
    }
}
