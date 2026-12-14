// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that typing, Backspace, Delete and paragraph breaks in plain paragraphs edit the runs they touch, capture the topology once and cost a linear share of the document.</summary>
[NotInParallel]
public sealed class RichTextBoxTypingCostTests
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
    private const double AllowedGrowth = 5.5;

    /// <summary>The number of paragraphs of the small sample document.</summary>
    private const int SmallParagraphs = 3;

    /// <summary>The number of characters of the second paragraph of the small sample document.</summary>
    private const int BravoEnd = 5;

    /// <summary>The column after the two characters and the embedded element.</summary>
    private const int AfterEmbedded = 3;

    /// <summary>A column inside the second paragraph of the small sample document.</summary>
    private const int BravoInside = 2;

    /// <summary>The number of columns of the text that is deleted from the end of a long paragraph.</summary>
    private const int BeforeEnd = 3;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>Typing a character captures the topology of the document once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingCapturesTheTopologyOnce()
    {
        var box = CreateBox(ShortDocument);
        Type(box, "w");

        var captures = Snapshots(() => Type(box, "x"));

        await Assert.That(captures).IsEqualTo(1);
    }

    /// <summary>Backspace inside a paragraph captures the topology of the document once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceCapturesTheTopologyOnce()
    {
        var box = CreateBox(ShortDocument);
        Type(box, "w");
        Type(box, "w");

        var captures = Snapshots(() => Press(box, Key.Back));

        await Assert.That(captures).IsEqualTo(1);
    }

    /// <summary>Delete inside a paragraph captures the topology of the document once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteCapturesTheTopologyOnce()
    {
        var box = CreateBox(ShortDocument);
        Place(box, ShortDocument / Halves, Line.Length - BeforeEnd);
        Press(box, Key.Delete);

        var captures = Snapshots(() => Press(box, Key.Delete));

        await Assert.That(captures).IsEqualTo(1);
    }

    /// <summary>The number of topologies that a paragraph break or a join captures does not depend on the size of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphBreaksAndJoinsCaptureTheSameNumberOfTopologiesInEveryDocument()
    {
        var shortBox = CreateBox(ShortDocument);
        var longBox = CreateBox(LongDocument);

        var shortBreak = Snapshots(() => Press(shortBox, Key.Return));
        var longBreak = Snapshots(() => Press(longBox, Key.Return));
        var shortJoin = Snapshots(() => Press(shortBox, Key.Back));
        var longJoin = Snapshots(() => Press(longBox, Key.Back));

        await Assert.That(longBreak).IsEqualTo(shortBreak);
        await Assert.That(longJoin).IsEqualTo(shortJoin);
    }

    /// <summary>A keystroke allocates in proportion to the size of the document, not to its square: the rebuild of every paragraph is gone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAllocationGrowsLinearlyWithTheDocument()
    {
        var shortBytes = AllocatedByTyping(ShortDocument);
        var longBytes = AllocatedByTyping(LongDocument);

        await Assert.That((double)longBytes).IsLessThan(shortBytes * AllowedGrowth);
    }

    /// <summary>Backspace and Delete allocate in proportion to the size of the document, not to its square.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingAllocationGrowsLinearlyWithTheDocument()
    {
        var shortBytes = AllocatedByDeleting(ShortDocument);
        var longBytes = AllocatedByDeleting(LongDocument);

        await Assert.That((double)longBytes).IsLessThan(shortBytes * AllowedGrowth);
    }

    /// <summary>Typing at the end of a run, in the middle of it and at the start of a paragraph changes the text of the run that holds the caret and leaves every paragraph and run in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingChangesTheTextOfTheRunAndKeepsTheParagraphsAndRuns()
    {
        var box = CreateSmall();
        var before = Identities(box);
        var run = (Run)Paragraphs(box)[1].Inlines.FirstInline;
        Place(box, 1, BravoEnd);
        Type(box, "x");
        Type(box, "y");
        Place(box, 1, BravoInside);
        Type(box, "z");
        Place(box, 1, 0);
        Type(box, "w");

        await Assert.That(SameElements(before, Identities(box))).IsTrue();
        await Assert.That(Paragraphs(box)[1].Inlines.FirstInline).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("wBrzavoxy");
        await Assert.That(Paragraphs(box)[1].Inlines.Count).IsEqualTo(1);
    }

    /// <summary>Backspace and Delete inside a paragraph remove text from the run that holds the caret and leave every paragraph and run in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAndDeleteChangeTheTextOfTheRunAndKeepTheParagraphsAndRuns()
    {
        var box = CreateSmall();
        var before = Identities(box);
        var run = (Run)Paragraphs(box)[1].Inlines.FirstInline;
        Place(box, 1, BravoEnd);
        Press(box, Key.Back);
        Place(box, 1, 1);
        Press(box, Key.Delete);
        Place(box, 1, 1);
        Press(box, Key.Back);

        await Assert.That(SameElements(before, Identities(box))).IsTrue();
        await Assert.That(run.Text).IsEqualTo("av");
    }

    /// <summary>A paragraph break keeps the paragraph that is split and its run, and a join keeps the first paragraph and its run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreaksAndJoinsKeepTheFirstParagraphAndItsRun()
    {
        var box = CreateSmall();
        var first = Paragraphs(box)[1];
        var run = (Run)first.Inlines.FirstInline;
        Place(box, 1, BravoEnd);
        Press(box, Key.Return);
        var afterBreak = Paragraphs(box).Count;
        var keptOnBreak = ReferenceEquals(Paragraphs(box)[1], first) && ReferenceEquals(first.Inlines.FirstInline, run);
        Press(box, Key.Back);

        await Assert.That(afterBreak).IsEqualTo(SmallParagraphs + 1);
        await Assert.That(keptOnBreak).IsTrue();
        await Assert.That(Paragraphs(box).Count).IsEqualTo(SmallParagraphs);
        await Assert.That(Paragraphs(box)[1]).IsSameReferenceAs(first);
        await Assert.That(first.Inlines.FirstInline).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("Bravo");
    }

    /// <summary>Typing at the end of a paragraph that holds a run and an embedded element keeps the embedded element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingKeepsAnEmbeddedElementOfTheParagraph()
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        var container = new InlineUIContainer(new Button());
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(container);
        paragraph.Inlines.Add(new Run("cd"));
        box.Document.Blocks.Add(paragraph);
        box.ClearUndo();
        Place(box, 0, AfterEmbedded);
        Type(box, "x");

        await Assert.That(paragraph.Inlines.Contains(container)).IsTrue();
        await Assert.That(PlainText(box)).Contains("xcd");
        await Assert.That(container.Child).IsTypeOf<Button>();
    }

    /// <summary>Typing into a document without blocks creates the paragraph that holds the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingIntoADocumentWithoutBlocksCreatesAParagraph()
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        box.ClearUndo();
        Type(box, "x");

        await Assert.That(PlainText(box)).Contains("x");
        await Assert.That(box.Document.Blocks.Count).IsGreaterThan(0);
    }

    /// <summary>Undo and redo of a typed run restore the text, which the edit in place changed in the same run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoAndRedoRestoreTheTextOfEveryKeystroke()
    {
        var box = CreateSmall();
        Place(box, 1, BravoEnd);
        var states = new List<string> { PlainText(box) };
        foreach (var character in "xyz")
        {
            Type(box, character.ToString());
            states.Add(PlainText(box));
        }

        var steps = states.Count - 1;
        var undone = new List<string>();
        for (var step = 0; step < steps; step++)
        {
            _ = box.Undo();
            undone.Add(PlainText(box));
        }

        var redone = new List<string>();
        for (var step = 0; step < steps; step++)
        {
            _ = box.Redo();
            redone.Add(PlainText(box));
        }

        for (var step = 0; step < steps; step++)
        {
            await Assert.That(undone[step]).IsEqualTo(states[steps - step - 1]);
            await Assert.That(redone[step]).IsEqualTo(states[step + 1]);
        }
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

    /// <summary>Creates the small plain document of the scenarios.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateSmall() => Create("plain");

    /// <summary>Gets the paragraphs and their inlines of a document in a list that compares by reference, which shows whether an edit kept them.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The elements in document order.</returns>
    private static List<TextElement> Identities(RichTextBox box)
    {
        var elements = new List<TextElement>();
        foreach (var paragraph in Paragraphs(box))
        {
            elements.Add(paragraph);
            foreach (var inline in paragraph.Inlines)
            {
                elements.Add(inline);
            }
        }

        return elements;
    }

    /// <summary>Checks that two lists hold the same elements.</summary>
    /// <param name="expected">The elements before an edit.</param>
    /// <param name="actual">The elements after it.</param>
    /// <returns>Whether every element is the same object as the one at its place in the other list.</returns>
    private static bool SameElements(List<TextElement> expected, List<TextElement> actual)
    {
        if (expected.Count != actual.Count)
        {
            return false;
        }

        for (var index = 0; index < expected.Count; index++)
        {
            if (!ReferenceEquals(expected[index], actual[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Counts the topologies that an action captures.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The number of captures.</returns>
    private static long Snapshots(Action action)
    {
        var before = FlowInternals.SymbolSnapshotBuildCount;
        action();
        return FlowInternals.SymbolSnapshotBuildCount - before;
    }

    /// <summary>Measures what typing allocates in a document.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedByTyping(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Type(box, "w");
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var keystroke = 0; keystroke < Keystrokes; keystroke++)
        {
            Type(box, "x");
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }

    /// <summary>Measures what Backspace and Delete allocate in a document.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedByDeleting(int paragraphs)
    {
        var box = CreateBox(paragraphs);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Press(box, Key.Back);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var keystroke = 0; keystroke < Keystrokes; keystroke++)
        {
            Press(box, Key.Back);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }
}
