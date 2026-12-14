// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that remembering the document for undo costs what the edit changes and not the size of the document.</summary>
[NotInParallel]
public sealed class RichTextBoxUndoCostTests
{
    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of keystrokes before the measured ones.</summary>
    private const int WarmUps = 4;

    /// <summary>The number of keystrokes that the allocation is measured over.</summary>
    private const int Keystrokes = 6;

    /// <summary>The share by which the allocation of the long document may exceed the one of the short document, which is four times as large.</summary>
    private const double AllowedGrowth = 1.5;

    /// <summary>The number of bytes by which the allocation of a keystroke may differ for reasons that are not the document.</summary>
    private const long Slack = 8192;

    /// <summary>The number of units that the large history holds.</summary>
    private const int LargeHistory = 1000;

    /// <summary>The number of units that the small history holds.</summary>
    private const int SmallHistory = 100;

    /// <summary>The number of bytes by which the allocation of an edit may differ between a large and a small history.</summary>
    private const long AllowedHistoryDifference = 2048;

    /// <summary>The number of blocks that a join clones: the paragraph it makes and the one on each side.</summary>
    private const int JoinAndNeighbours = 3;

    /// <summary>The number of paragraphs of the document of the history tests.</summary>
    private const int HistoryParagraphs = 3;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>Typing a character clones the paragraph that it changes and no other block, and no whole document.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ShortDocument)]
    [Arguments(LongDocument)]
    public async Task TypingClonesOnlyTheEditedParagraph(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        Type(box, "w");

        var (documents, blocks) = Clones(() => Type(box, "x"));

        await Assert.That(documents).IsEqualTo(0);
        await Assert.That(blocks).IsEqualTo(1);
    }

    /// <summary>Backspace and Delete inside a paragraph clone that paragraph and no other block, and no whole document.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ShortDocument)]
    [Arguments(LongDocument)]
    public async Task BackspaceAndDeleteCloneOnlyTheEditedParagraph(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        Type(box, "w");
        Type(box, "w");

        var backspace = Clones(() => Press(box, Key.Back));
        Place(box, paragraphs / Halves, 1);
        var delete = Clones(() => Press(box, Key.Delete));

        await Assert.That(backspace.Documents).IsEqualTo(0);
        await Assert.That(backspace.Blocks).IsEqualTo(1);
        await Assert.That(delete.Documents).IsEqualTo(0);
        await Assert.That(delete.Blocks).IsEqualTo(1);
    }

    /// <summary>After the first edit, which remembers the whole document, a break clones the two paragraphs it makes and a join the one it makes and its neighbours.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ShortDocument)]
    [Arguments(LongDocument)]
    public async Task ParagraphBreaksAndJoinsCloneOnlyTheParagraphsTheyMake(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        Type(box, "w");

        var split = Clones(() => Press(box, Key.Return));
        var join = Clones(() => Press(box, Key.Back));

        await Assert.That(split.Documents).IsEqualTo(0);
        await Assert.That(split.Blocks).IsEqualTo(Halves);
        await Assert.That(join.Documents).IsEqualTo(0);
        await Assert.That(join.Blocks).IsEqualTo(JoinAndNeighbours);
    }

    /// <summary>What remembering the document for undo allocates for a keystroke does not grow with the document: the clone is as large as the edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingSnapshotAllocationDoesNotGrowWithTheDocument()
    {
        var shortBytes = AllocatedByTyping(ShortDocument);
        var longBytes = AllocatedByTyping(LongDocument);

        await Assert.That((double)longBytes).IsLessThan((shortBytes * AllowedGrowth) + Slack);
    }

    /// <summary>What remembering the document for undo allocates for Backspace does not grow with the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceSnapshotAllocationDoesNotGrowWithTheDocument()
    {
        var shortBytes = AllocatedByBackspace(ShortDocument);
        var longBytes = AllocatedByBackspace(LongDocument);

        await Assert.That((double)longBytes).IsLessThan((shortBytes * AllowedGrowth) + Slack);
    }

    /// <summary>An edit allocates the same when the history is at its limit, whether the limit is large or small: the history that is cut to the limit is not copied for every edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditsAtTheUndoLimitDoNotCopyTheHistory()
    {
        var small = AllocatedAtLimit(SmallHistory);
        var large = AllocatedAtLimit(LargeHistory);

        await Assert.That(large - small).IsLessThan(AllowedHistoryDifference);
    }

    /// <summary>A change that does not come from an edit in place remembers the whole document, because nothing says which blocks it changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnExternalChangeClonesTheWholeDocument()
    {
        var box = CreateBox(ShortDocument);
        Type(box, "w");
        var paragraph = (Paragraph)box.Document.Blocks.FirstBlock;

        var clones = Clones(() => paragraph.Inlines.Add(new Run("EXT")));

        await Assert.That(clones.Documents).IsEqualTo(1);
        await Assert.That(clones.Blocks).IsEqualTo(ShortDocument);
    }

    /// <summary>An edit in a document that holds an embedded element remembers the whole document, whose snapshots are bound to one clone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInADocumentWithAnEmbeddedElementClonesTheWholeDocument()
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(new InlineUIContainer(new Button()));
        paragraph.Inlines.Add(new Run("cd"));
        box.Document.Blocks.Add(paragraph);
        box.Document.Blocks.Add(new Paragraph(new Run(Line)));
        box.ClearUndo();
        Place(box, 1, Line.Length);
        Type(box, "w");

        var clones = Clones(() => Type(box, "x"));

        await Assert.That(clones.Documents).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Creates an editor of plain paragraphs with the caret at the end of the middle one.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateBox(int paragraphs)
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        for (var index = 0; index < paragraphs; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run(Line)));
        }

        box.ClearUndo();
        Place(box, paragraphs / Halves, Line.Length);
        return box;
    }

    /// <summary>Counts the whole documents and the blocks that an action clones.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The numbers of cloned documents and of cloned blocks.</returns>
    private static (long Documents, long Blocks) Clones(Action action)
    {
        var documents = FlowInternals.DocumentCloneCount;
        var blocks = FlowInternals.BlockCloneCount;
        action();
        return (FlowInternals.DocumentCloneCount - documents, FlowInternals.BlockCloneCount - blocks);
    }

    /// <summary>Measures what remembering the document allocates for a keystroke of typing.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedByTyping(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Type(box, "w");
        }

        var before = FlowInternals.CapturedBytes;
        for (var keystroke = 0; keystroke < Keystrokes; keystroke++)
        {
            Type(box, "x");
        }

        return (FlowInternals.CapturedBytes - before) / Keystrokes;
    }

    /// <summary>Measures what remembering the document allocates for a keystroke of Backspace.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedByBackspace(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Type(box, "w");
        }

        for (var warm = 0; warm < WarmUps; warm++)
        {
            Press(box, Key.Back);
        }

        var before = FlowInternals.CapturedBytes;
        for (var keystroke = 0; keystroke < Keystrokes; keystroke++)
        {
            Press(box, Key.Back);
        }

        return (FlowInternals.CapturedBytes - before) / Keystrokes;
    }

    /// <summary>Measures what typing allocates in a small document whose history is at its limit.</summary>
    /// <param name="limit">The undo limit.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedAtLimit(int limit)
    {
        var box = CreateBox(HistoryParagraphs);
        box.UndoLimit = limit;
        for (var edit = 0; edit < limit + WarmUps; edit++)
        {
            TypeAndErase(box);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var keystroke = 0; keystroke < Keystrokes; keystroke++)
        {
            TypeAndErase(box);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }

    /// <summary>Types a character and erases it, which makes two undo units and leaves the text as it was.</summary>
    /// <param name="box">The editor.</param>
    private static void TypeAndErase(RichTextBox box)
    {
        Type(box, "w");
        Press(box, Key.Back);
    }
}
