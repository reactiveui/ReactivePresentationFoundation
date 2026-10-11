// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorLists.cs.
namespace System.Windows.Documents;

/// <summary>Indents and outdents the paragraphs that are no list items.</summary>
internal static partial class TextEditorLists
{
    /// <summary>Indents the paragraph of the caret: its first line first, then its whole margin.</summary>
    /// <param name="document">The document.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="increase">Whether to indent, otherwise outdent.</param>
    private static void IndentParagraph(FlowDocument document, Paragraph paragraph, bool increase)
    {
        var indent = paragraph.TextIndent;
        if (increase && indent < 0)
        {
            paragraph.TextIndent = 0;
        }
        else if (increase && indent < IndentStep)
        {
            paragraph.TextIndent = IndentStep;
        }
        else if (!increase && indent > IndentStep)
        {
            paragraph.TextIndent = IndentStep;
        }
        else if (!increase && indent > 0)
        {
            paragraph.TextIndent = 0;
        }
        else
        {
            ShiftMargin(paragraph, increase ? IndentStep : -IndentStep, document.FlowDirection);
        }
    }

    /// <summary>Moves the leading margin of every paragraph of a range.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The paragraphs.</param>
    /// <param name="delta">The change of the margin.</param>
    private static void ShiftMargins(FlowDocument document, ParagraphRange range, double delta)
    {
        foreach (var paragraph in ParagraphsOf(document, range))
        {
            ShiftMargin(paragraph, delta, document.FlowDirection);
        }
    }

    /// <summary>Moves the leading margin of a block, which is the left one unless the block flows the other way than its document.</summary>
    /// <param name="block">The block.</param>
    /// <param name="delta">The change of the margin.</param>
    /// <param name="documentFlow">The flow direction of the document.</param>
    private static void ShiftMargin(Block block, double delta, FlowDirection documentFlow)
    {
        var margin = block.Margin;
        var shifted = block.FlowDirection == documentFlow
            ? new Thickness(Math.Max(0, Zero(margin.Left) + delta), margin.Top, margin.Right, margin.Bottom)
            : new Thickness(margin.Left, margin.Top, Math.Max(0, Zero(margin.Right) + delta), margin.Bottom);
        if (shifted == margin)
        {
            return;
        }

        block.Margin = shifted;
    }

    /// <summary>Reads a margin component as zero when it is not a number.</summary>
    /// <param name="value">The component.</param>
    /// <returns>The component, or zero.</returns>
    private static double Zero(double value) => double.IsNaN(value) ? 0 : value;
}
