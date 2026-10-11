// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a change of the text of a run does not capture the topology of the whole document when no position and no record of the changes reads it.</summary>
[NotInParallel]
public sealed class FlowDocumentRunEditCostTests
{
    /// <summary>The number of paragraphs of the short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of the long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of letters that the paragraphs use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The index of the paragraph whose run is edited.</summary>
    private const int Edited = 2;

    /// <summary>The number of edits that the cost is measured over.</summary>
    private const int Edits = 4;

    /// <summary>The bytes that an edit may allocate for each paragraph of the document; a capture of the topology of the document is many times more.</summary>
    private const int BytesPerParagraph = 64;

    /// <summary>
    /// What a change of the text of a run allocates grows little with the paragraphs of the document when no position points into it and no one records its
    /// changes: the topology of the document before the change is not captured, because nothing would read it.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhatAnEditOfARunAllocatesGrowsLittleWithTheParagraphsOfTheDocument()
    {
        var shortCost = MeasureRunEdit(ShortDocument);
        var longCost = MeasureRunEdit(LongDocument);
        var perParagraph = (longCost - shortCost) / (LongDocument - ShortDocument);

        await Assert.That(perParagraph).IsLessThan(BytesPerParagraph).Because($"short {shortCost} bytes, long {longCost} bytes per edit");
    }

    /// <summary>A position in the document still moves with a change of the text of a run before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APositionAfterTheEditedRunMovesWithTheEdit()
    {
        var document = CreateDocument(ShortDocument);
        var next = (Paragraph)BlockAt(document, Edited + 1);
        var position = next.ContentStart;
        var before = document.ContentStart.GetOffsetToPosition(position);
        var run = (Run)((Paragraph)BlockAt(document, Edited)).Inlines.FirstInline;

        run.Text += "longer";

        await Assert.That(document.ContentStart.GetOffsetToPosition(position)).IsEqualTo(before + "longer".Length);
        await Assert.That(position.Paragraph).IsSameReferenceAs(next);
    }

    /// <summary>Measures what changes of the text of a run of a document allocate, on average over a few edits.</summary>
    /// <param name="paragraphs">The number of paragraphs of the document.</param>
    /// <returns>The bytes that the current thread allocated for one edit.</returns>
    private static long MeasureRunEdit(int paragraphs)
    {
        var document = CreateDocument(paragraphs);
        var run = (Run)((Paragraph)BlockAt(document, Edited)).Inlines.FirstInline;
        var texts = new string[Edits];
        for (var edit = 0; edit < Edits; edit++)
        {
            texts[edit] = Lines(ParagraphLines, (char)('n' + edit));
        }

        run.Text = Lines(ParagraphLines, 'k');
        long total = 0;
        for (var edit = 0; edit < Edits; edit++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            run.Text = texts[edit];
            total += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        return total / Edits;
    }

    /// <summary>Creates a document of paragraphs of two lines each.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument(int paragraphs)
    {
        var document = Document();
        for (var index = 0; index < paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % LettersInUse))));
        }

        return document;
    }
}
