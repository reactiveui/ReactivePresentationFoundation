// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;
using static RPF.Presentation.Tests.RichTextBoxUndoScenarios;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that undo and redo restore the text, the formatting, the structure and the selection of every state of a document, whatever the history holds.</summary>
[NotInParallel]
public sealed class RichTextBoxUndoSnapshotTests
{
    /// <summary>The text that the edits type.</summary>
    private const string Typed = "Bravox";

    /// <summary>The number of edits that the undo limit tests make.</summary>
    private const int Edits = 7;

    /// <summary>The number of states that the history keeps in the undo limit tests.</summary>
    private const int Limit = 3;

    /// <summary>The size of the document font that an external change sets.</summary>
    private const double LargeFont = 30;

    /// <summary>The index of the paragraph that the external changes add a run to.</summary>
    private const int ExternalParagraph = 2;

    /// <summary>The index of a paragraph far from the typed one.</summary>
    private const int FarParagraph = 24;

    /// <summary>The number of characters of the second paragraph of the plain document.</summary>
    private const int BravoEnd = 5;

    /// <summary>The column after the first two characters of a paragraph.</summary>
    private const int SecondColumn = 2;

    /// <summary>The column after the first three characters of a paragraph.</summary>
    private const int ThirdColumn = 3;

    /// <summary>Undoing and redoing the edits of a sample document passes through every state of its text, runs and formatting, whichever blocks hold the edited paragraphs.</summary>
    /// <param name="name">The name of the sample document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Plain)]
    [Arguments(Formatted)]
    [Arguments(WithList)]
    [Arguments(WithTable)]
    [Arguments(Long)]
    [Arguments(Formatting)]
    [Arguments(Embedded)]
    public async Task UndoAndRedoPassThroughEveryStateOfTheEdits(string name)
    {
        var box = CreateBox(name, out _);
        var journey = Walk(box, StepsFor(name));

        for (var index = 0; index < journey.Before.Length; index++)
        {
            await Assert.That(journey.Undone[index].Document).IsEqualTo(journey.Before[index].Document);
            await Assert.That(journey.Redone[index].Document).IsEqualTo(journey.After[index].Document);
        }
    }

    /// <summary>Undoing and redoing edits next to an embedded element keeps the element in the paragraph and its child the same object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoAndRedoKeepTheEmbeddedElement()
    {
        var box = CreateBox(Embedded, out var button);
        _ = Walk(box, StepsFor(Embedded));
        _ = box.Undo();
        _ = box.Undo();
        InlineUIContainer? container = null;
        foreach (var inline in Paragraphs(box)[0].Inlines)
        {
            container ??= inline as InlineUIContainer;
        }

        await Assert.That(container).IsNotNull();
        await Assert.That(container!.Child).IsSameReferenceAs(button);
    }

    /// <summary>The oldest states fall out of a history that has a limit, and the newest ones can be undone and redone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoLimitKeepsTheNewestStates()
    {
        var box = Create(Plain);
        box.UndoLimit = Limit;
        Place(box, 1, BravoEnd);
        var states = new List<string> { Describe(box).Document };
        for (var edit = 0; edit < Edits; edit++)
        {
            Type(box, ((char)('a' + edit)).ToString());
            states.Add(Describe(box).Document);
        }

        var undone = 0;
        while (box.Undo())
        {
            undone++;
        }

        var oldest = Describe(box).Document;
        var redone = 0;
        while (box.Redo())
        {
            redone++;
        }

        await Assert.That(undone).IsEqualTo(Limit);
        await Assert.That(redone).IsEqualTo(Limit);
        await Assert.That(oldest).IsEqualTo(states[Edits - Limit]);
        await Assert.That(Describe(box).Document).IsEqualTo(states[Edits]);
    }

    /// <summary>A history that grew and is limited afterwards holds the newest units after the next edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoweringTheUndoLimitTrimsTheHistoryAtTheNextEdit()
    {
        var box = Create(Plain);
        Place(box, 1, BravoEnd);
        for (var edit = 0; edit < Edits; edit++)
        {
            Type(box, ((char)('a' + edit)).ToString());
        }

        box.UndoLimit = Limit;
        Type(box, "z");
        var afterLast = Describe(box).Document;
        var undone = 0;
        while (box.Undo())
        {
            undone++;
        }

        var redone = 0;
        while (box.Redo())
        {
            redone++;
        }

        await Assert.That(undone).IsEqualTo(Limit);
        await Assert.That(redone).IsEqualTo(Limit);
        await Assert.That(Describe(box).Document).IsEqualTo(afterLast);
    }

    /// <summary>A history with no room records nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnUndoLimitOfZeroRecordsNothing()
    {
        var box = Create(Plain);
        box.UndoLimit = 0;
        Place(box, 1, BravoEnd);
        Type(box, "x");

        await Assert.That(box.Undo()).IsFalse();
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>A change that does not go through the editor, far from the paragraph that is edited, is part of the state that the next edit is undone to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnExternalChangeFarFromTheEditIsKeptByTheNextUndo()
    {
        var box = CreateLong();
        Place(box, TypedParagraph, SecondColumn);
        Type(box, "a");
        var afterTyping = PlainText(box);
        Paragraphs(box)[ExternalParagraph].Inlines.Add(new Run("EXT"));
        Paragraphs(box)[FarParagraph].FontWeight = FontWeights.Bold;
        var afterExternal = PlainText(box);
        Place(box, TypedParagraph, ThirdColumn);
        Type(box, "b");

        _ = box.Undo();
        var firstUndo = PlainText(box);
        var farWeight = Paragraphs(box)[FarParagraph].FontWeight;
        _ = box.Undo();
        var secondUndo = PlainText(box);
        var farWeightBefore = Paragraphs(box)[FarParagraph].FontWeight;
        _ = box.Undo();
        var thirdUndo = PlainText(box);

        await Assert.That(firstUndo).IsEqualTo(afterExternal);
        await Assert.That(farWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(secondUndo).IsEqualTo(afterExternal);
        await Assert.That(farWeightBefore).IsEqualTo(FontWeights.Normal);
        await Assert.That(thirdUndo).IsEqualTo(afterTyping);
    }

    /// <summary>Changing the formatting of the document itself between edits is a unit of the history, and undoing it restores the formatting that the edits before it saw.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoRestoresTheFormattingOfTheDocumentItself()
    {
        var box = Create(Plain);
        Place(box, 1, BravoEnd);
        Type(box, "x");
        var before = box.Document.FontSize;
        box.Document.FontSize = LargeFont;
        Type(box, "y");

        _ = box.Undo();
        var afterFirstUndo = (Text: PlainText(box), box.Document.FontSize);
        _ = box.Undo();
        var afterSecondUndo = (Text: PlainText(box), box.Document.FontSize);
        _ = box.Undo();
        var afterThirdUndo = (Text: PlainText(box), box.Document.FontSize);

        await Assert.That(afterFirstUndo.Text).Contains(Typed);
        await Assert.That(afterFirstUndo.Text).DoesNotContain($"{Typed}y");
        await Assert.That(afterFirstUndo.FontSize).IsEqualTo(LargeFont);
        await Assert.That(afterSecondUndo.Text).Contains(Typed);
        await Assert.That(afterSecondUndo.FontSize).IsEqualTo(before);
        await Assert.That(afterThirdUndo.Text).DoesNotContain(Typed);
        await Assert.That(afterThirdUndo.FontSize).IsEqualTo(before);
    }

    /// <summary>An edit after an undo starts a new history: redo is gone and undo goes back through the states before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterAnUndoStartsANewHistory()
    {
        var box = CreateLong();
        Place(box, TypedParagraph, LongLine);
        var start = PlainText(box);
        Type(box, "a");
        var afterA = PlainText(box);
        Type(box, "b");
        Type(box, "c");
        _ = box.Undo();
        _ = box.Undo();
        Type(box, "z");
        var afterZ = PlainText(box);

        await Assert.That(box.CanRedo).IsFalse();
        _ = box.Undo();
        await Assert.That(PlainText(box)).IsEqualTo(afterA);
        _ = box.Redo();
        await Assert.That(PlainText(box)).IsEqualTo(afterZ);
        _ = box.Undo();
        _ = box.Undo();
        await Assert.That(PlainText(box)).IsEqualTo(start);
        await Assert.That(box.Undo()).IsFalse();
    }

    /// <summary>Snapshots of the history never become part of the live document: its blocks stay children of the document, and edits after an undo leave the states of the history alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotsNeverBecomePartOfTheLiveDocument()
    {
        var box = CreateLong();
        Place(box, TypedParagraph, LongLine);
        Type(box, "a");
        Type(box, "b");
        var afterB = PlainText(box);
        _ = box.Undo();
        _ = box.Redo();
        Type(box, "c");
        _ = box.Undo();
        var undoneC = PlainText(box);
        _ = box.Undo();
        _ = box.Undo();
        _ = box.Redo();
        _ = box.Redo();

        var foreign = 0;
        foreach (var block in box.Document.Blocks)
        {
            if (!ReferenceEquals(block.Parent, box.Document))
            {
                foreign++;
            }
        }

        await Assert.That(foreign).IsEqualTo(0);
        await Assert.That(box.Document.Blocks.Count).IsEqualTo(LongParagraphs);
        await Assert.That(undoneC).IsEqualTo(afterB);
        await Assert.That(PlainText(box)).IsEqualTo(afterB);
    }
}
