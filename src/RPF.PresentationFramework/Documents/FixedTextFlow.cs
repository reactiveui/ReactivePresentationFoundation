// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
using System.Globalization;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Orders the text runs of a fixed page as WPF reads them and decides where its flow text has spaces and paragraph breaks.</summary>
internal static class FixedTextFlow
{
    /// <summary>The share of the larger height by which the distance of two runs on one line may differ before they stop being adjacent.</summary>
    private const double AdjacentRatio = 0.05;

    /// <summary>The regular space, the only character that is a space for the heuristics.</summary>
    private const char Space = ' ';

    /// <summary>The languages whose words are written without spaces.</summary>
    private static readonly string[] AdjacentLanguages =
        ["zh-Hans", "zh-Hant", "zh-HK", "zh-MO", "zh-CN", "zh-SG", "zh-TW", "ja-JP", "ko-KR", "th-TH"];

    /// <summary>Puts the text runs of a page in reading order and divides them into flow elements.</summary>
    /// <param name="markupRuns">The runs in markup order.</param>
    /// <param name="page">The page.</param>
    /// <param name="structure">The story fragments of the page, or null to infer the structure from the layout.</param>
    /// <returns>The runs in reading order, each with what separates it from the run before it, and the flow elements that hold them.</returns>
    internal static FixedFlowPage Order(List<FixedTextRun> markupRuns, FixedPage page, StoryFragments? structure = null)
    {
        var flow = structure is not null ? FixedStructureFlow.Build(markupRuns, page, structure) : BuildFromLayout(markupRuns, page);
        FixedLogicalLinks.Apply(flow, page);
        return flow;
    }

    /// <summary>Adds the runs of a block to the runs in reading order.</summary>
    /// <param name="block">The block.</param>
    /// <param name="paragraph">The index of the paragraph of the block.</param>
    /// <param name="ordered">The runs so far.</param>
    /// <param name="line">The index of the last line so far; updated.</param>
    internal static void AddBlock(FixedSomBlock block, int paragraph, List<FixedTextRun> ordered, ref int line)
    {
        if (block.Image is { } image)
        {
            line++;
            ordered.Add(image.Source with { Break = FixedTextBreak.Paragraph, Line = line, Paragraph = paragraph });
            return;
        }

        FixedSomTextRun? previous = null;
        foreach (var run in block.Runs)
        {
            var comparison = previous is null ? FixedGlyphComparison.DifferentLine : CompareGlyphs(previous.Glyphs, run.Glyphs);
            line += comparison == FixedGlyphComparison.DifferentLine ? 1 : 0;
            if (previous is not null && IsNonContiguous(previous, run, comparison))
            {
                ordered[^1] = ordered[^1] with { Text = ordered[^1].Text + Space, TrailingSpace = true };
            }

            ordered.Add(run.Source with { Break = previous is null ? FixedTextBreak.Paragraph : FixedTextBreak.None, Line = line, Paragraph = paragraph });
            previous = run;
        }
    }

    /// <summary>Puts the text runs of a page in reading order and divides them into flow elements as the layout of the page suggests.</summary>
    /// <param name="markupRuns">The runs in markup order.</param>
    /// <param name="page">The page.</param>
    /// <returns>The runs and flow elements.</returns>
    private static FixedFlowPage BuildFromLayout(List<FixedTextRun> markupRuns, FixedPage page)
    {
        var flow = new FixedFlowPage();

        // FixedSOMPageConstructor gives the page the compatible culture of its language, and FixedSOMPage.SetRTFProperties puts it on the section of the page.
        var pageLanguage = page.Language;
        var compatibleName = pageLanguage.GetCompatibleCulture().IetfLanguageTag;
        var pageName = pageLanguage.IetfLanguageTag;
        flow.Language = string.Equals(compatibleName, pageName, StringComparison.OrdinalIgnoreCase) ? pageLanguage : XmlLanguage.GetLanguage(compatibleName);
        flow.Root.TakesPageLanguage = true;
        foreach (var group in FixedSomPageBuilder.Build(markupRuns, page))
        {
            AddBoxes(group.Boxes, flow, flow.Root);
        }

        return flow;
    }

    /// <summary>Adds the runs of the blocks, tables and groups of a group or a cell to the runs in reading order; a table is read cell by cell, row by row.</summary>
    /// <param name="boxes">The blocks and tables.</param>
    /// <param name="flow">The page that receives the runs.</param>
    /// <param name="parent">The flow element that holds the blocks.</param>
    private static void AddBoxes(List<IFixedSomBox> boxes, FixedFlowPage flow, FixedFlowNode parent)
    {
        foreach (var box in boxes)
        {
            if (box is FixedSomBlock block)
            {
                if (flow.AddBlock(parent, block) is { } paragraph)
                {
                    paragraph.IsRightToLeft = block.IsRtl;
                }
            }
            else if (box is FixedSomTable table)
            {
                AddTable(table, flow, parent);
            }
            else if (box is FixedSomGroup group)
            {
                // A group of a cell makes no element of its own; its boxes are read in the cell.
                AddBoxes(group.Boxes, flow, parent);
            }
        }
    }

    /// <summary>Adds the runs of the cells of a table to the runs in reading order, and the table to the flow elements.</summary>
    /// <param name="table">The table.</param>
    /// <param name="flow">The page that receives the runs.</param>
    /// <param name="parent">The flow element that holds the table.</param>
    private static void AddTable(FixedSomTable table, FixedFlowPage flow, FixedFlowNode parent)
    {
        var tableNode = parent.Add(new(FixedFlowKind.Table));
        var rowGroup = tableNode.Add(new(FixedFlowKind.TableRowGroup));
        foreach (var row in table.Rows)
        {
            var rowNode = rowGroup.Add(new(FixedFlowKind.TableRow));
            foreach (var cell in row.Cells)
            {
                var cellNode = rowNode.Add(new(FixedFlowKind.TableCell) { ColumnSpan = cell.ColumnSpan });
                AddBoxes(cell.Boxes, flow, cellNode);
            }
        }
    }

    /// <summary>Gets whether the language of a culture is written without spaces between words.</summary>
    /// <param name="culture">The culture.</param>
    /// <returns>True for Chinese, Japanese, Korean and Thai.</returns>
    private static bool AlwaysAdjacent(CultureInfo culture)
    {
        for (var index = 0; index < AdjacentLanguages.Length; index++)
        {
            if (string.Equals(culture.Name, AdjacentLanguages[index], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a character is a hyphen or a dash that a word can break at.</summary>
    /// <param name="target">The character.</param>
    /// <returns>True for the hyphens and dashes of Unicode and the soft hyphen.</returns>
    private static bool IsHyphen(char target) => target is '-' or '‐' or '‑' or '‒' or '–' or '−' or '\u00AD';

    /// <summary>Decides whether the text of the second run needs a space after the text of the first.</summary>
    /// <param name="previous">The first run.</param>
    /// <param name="current">The second run.</param>
    /// <param name="comparison">How the glyph elements of the runs lie to each other.</param>
    /// <returns>True when the runs are not adjacent.</returns>
    private static bool IsNonContiguous(FixedSomTextRun previous, FixedSomTextRun current, FixedGlyphComparison comparison)
    {
        if (previous.MarkupIndex == current.MarkupIndex)
        {
            return current.Source.StartIndex != previous.EndIndex;
        }

        if (!previous.Culture.Equals(current.Culture))
        {
            return true;
        }

        if (AlwaysAdjacent(previous.Culture))
        {
            return false;
        }

        if (previous.IsSideways != current.IsSideways)
        {
            return true;
        }

        return IsTextNonContiguous(previous, current, comparison);
    }

    /// <summary>Decides from the characters of two runs and their places whether the second needs a space after the first.</summary>
    /// <param name="previous">The first run.</param>
    /// <param name="current">The second run.</param>
    /// <param name="comparison">How the glyph elements of the runs lie to each other.</param>
    /// <returns>True when the runs are not adjacent.</returns>
    private static bool IsTextNonContiguous(FixedSomTextRun previous, FixedSomTextRun current, FixedGlyphComparison comparison)
    {
        var previousText = previous.Source.Text;
        if (previousText.Length == 0 || current.Source.Text.Length == 0 || previous.IsSideways)
        {
            return false;
        }

        var last = previousText[^1];
        if (last == Space)
        {
            return false;
        }

        return comparison is FixedGlyphComparison.DifferentLine or FixedGlyphComparison.Unknown ? !IsHyphen(last) : comparison != FixedGlyphComparison.Adjacent;
    }

    /// <summary>Compares the places of two glyph elements.</summary>
    /// <param name="first">The first element.</param>
    /// <param name="second">The second element.</param>
    /// <returns>Whether the second element is on another line, on the same line or adjacent to the first.</returns>
    private static FixedGlyphComparison CompareGlyphs(Glyphs first, Glyphs second)
    {
        if (ReferenceEquals(first, second))
        {
            return FixedGlyphComparison.SameLine;
        }

        return first.ToGlyphRun() is { } firstRun && second.ToGlyphRun() is { } secondRun
            ? CompareBoxes(first, GetBox(firstRun), second, GetBox(secondRun))
            : FixedGlyphComparison.DifferentLine;
    }

    /// <summary>Compares the places of two glyph elements from the boxes of their glyph runs.</summary>
    /// <param name="first">The first element.</param>
    /// <param name="box1">The box of the first element.</param>
    /// <param name="second">The second element.</param>
    /// <param name="box2">The box of the second element.</param>
    /// <returns>Whether the second element is on another line, on the same line or adjacent to the first.</returns>
    private static FixedGlyphComparison CompareBoxes(Glyphs first, Rect box1, Glyphs second, Rect box2)
    {
        var ltr1 = (first.BidiLevel & 1) == 0;
        var ltr2 = (second.BidiLevel & 1) == 0;
        var previousPoint = ltr1 ? box1.TopRight : box1.TopLeft;
        var currentPoint = ltr2 ? box2.TopLeft : box2.TopRight;
        if (second.TransformToVisual(first) is { } transform && transform.TryTransform(currentPoint, out var moved))
        {
            currentPoint = moved;
        }

        if (!FixedSomCompare.IsSameLine(currentPoint.Y - previousPoint.Y, box1.Height, box2.Height))
        {
            return FixedGlyphComparison.DifferentLine;
        }

        var distance = Math.Abs(currentPoint.X - previousPoint.X);
        var maxHeight = Math.Max(box1.Height, box2.Height);
        return ltr1 == ltr2 && (distance / maxHeight) < AdjacentRatio ? FixedGlyphComparison.Adjacent : FixedGlyphComparison.SameLine;
    }

    /// <summary>Gets the alignment box of a glyph run in the coordinates of its element.</summary>
    /// <param name="glyphRun">The glyph run.</param>
    /// <returns>The box.</returns>
    private static Rect GetBox(GlyphRun glyphRun)
    {
        var box = glyphRun.ComputeAlignmentBox();
        box.Offset(glyphRun.BaselineOrigin.X, glyphRun.BaselineOrigin.Y);
        return box;
    }
}
