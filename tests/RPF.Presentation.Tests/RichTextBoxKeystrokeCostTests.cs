// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that a keystroke in a laid out editor costs what the edited block costs: the layout of the other blocks is kept, the caret is found without
/// scanning the document, and the text of the document is not built when nobody reads it.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxKeystrokeCostTests
{
    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of keystrokes before the measured ones.</summary>
    private const int WarmUps = 1;

    /// <summary>The number of keystrokes that the cost is measured over.</summary>
    private const int Keystrokes = 3;

    /// <summary>The bytes that a keystroke may allocate in the long document, which is a fifth of what relaying the whole document out costs there.</summary>
    /// <remarks>What remains is the capture of the symbols of the document, which grows with the document and is the next thing to make cheaper.</remarks>
    private const long KeystrokeBudget = 1_000_000;

    /// <summary>The number of top level blocks that a keystroke inside a paragraph may lay out: the edited one and the ones that the layout resumes in front of and behind it.</summary>
    private const int EditedBlockBudget = 4;

    /// <summary>The width of the editors, which holds a paragraph on one line.</summary>
    private const double ViewWidth = 400;

    /// <summary>The height of the editors.</summary>
    private const double ViewHeight = 90;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Typing lays out the edited block and the blocks around it, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingLaysOutOnlyTheEditedBlock()
    {
        var shortBlocks = BlocksPerKeystroke(ShortDocument, static box => Type(box, "x"));
        var longBlocks = BlocksPerKeystroke(LongDocument, static box => Type(box, "x"));

        await Assert.That(shortBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
        await Assert.That(longBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
    }

    /// <summary>Backspace lays out the edited block and the blocks around it, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceLaysOutOnlyTheEditedBlock()
    {
        var shortBlocks = BlocksPerKeystroke(ShortDocument, static box => Press(box, Key.Back));
        var longBlocks = BlocksPerKeystroke(LongDocument, static box => Press(box, Key.Back));

        await Assert.That(shortBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
        await Assert.That(longBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
    }

    /// <summary>Every keystroke of a run of typing brings the layout from before it up to date, instead of building a layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryKeystrokeBringsTheLayoutUpToDate()
    {
        var box = CreateWarm(LongDocument, static box => Type(box, "x"));
        var before = FlowInternals.UpdatedLayoutCount;
        for (var index = 0; index < Keystrokes; index++)
        {
            Type(box, "x");
            LayOut(box);
        }

        await Assert.That(FlowInternals.UpdatedLayoutCount - before).IsEqualTo(Keystrokes);
    }

    /// <summary>Typing builds the text of the document no more often in a long document than in a short one, and not at all while nobody reads it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingBuildsNoPlainTextWhileNobodyReadsIt()
    {
        var shortBuilds = PlainTextBuildsPerKeystroke(ShortDocument);
        var longBuilds = PlainTextBuildsPerKeystroke(LongDocument);

        await Assert.That(shortBuilds).IsEqualTo(0);
        await Assert.That(longBuilds).IsEqualTo(0);
    }

    /// <summary>Typing in a laid out long document allocates a fraction of what laying the whole document out again costs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAllocatesAFractionOfALayoutOfTheDocument()
    {
        var longBytes = AllocatedPerKeystroke(LongDocument, static box => Type(box, "x"));

        await Assert.That(longBytes).IsLessThan(KeystrokeBudget);
    }

    /// <summary>Backspace in a laid out long document allocates a fraction of what laying the whole document out again costs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAllocatesAFractionOfALayoutOfTheDocument()
    {
        var longBytes = AllocatedPerKeystroke(LongDocument, static box => Press(box, Key.Back));

        await Assert.That(longBytes).IsLessThan(KeystrokeBudget);
    }

    /// <summary>Creates a laid out editor of plain paragraphs with the caret at the end of the middle one.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateBox(int paragraphs)
    {
        var box = new RichTextBox
        {
            IsUndoEnabled = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        box.Document.Blocks.Clear();
        box.Document.FontSize = FontSize;
        for (var index = 0; index < paragraphs; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run(Line)));
        }

        box.ClearUndo();
        Place(box, paragraphs / Halves, Line.Length);
        LayOut(box);
        return box;
    }

    /// <summary>Lays an editor out as the dispatcher does after an edit.</summary>
    /// <param name="box">The editor.</param>
    private static void LayOut(RichTextBox box)
    {
        box.Measure(new(ViewWidth, ViewHeight));
        box.Arrange(new(0, 0, ViewWidth, ViewHeight));
    }

    /// <summary>Makes an editor ready: the keystrokes that the cost is not measured over.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="keystroke">The keystroke.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateWarm(int paragraphs, Action<RichTextBox> keystroke)
    {
        var box = CreateBox(paragraphs);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            keystroke(box);
            LayOut(box);
        }

        return box;
    }

    /// <summary>Measures the top level blocks that a keystroke and the layout after it lay out.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="keystroke">The keystroke.</param>
    /// <returns>The blocks for one keystroke.</returns>
    private static long BlocksPerKeystroke(int paragraphs, Action<RichTextBox> keystroke)
    {
        var box = CreateWarm(paragraphs, keystroke);
        var before = FlowInternals.LaidOutBlockCount;
        for (var index = 0; index < Keystrokes; index++)
        {
            keystroke(box);
            LayOut(box);
        }

        return (FlowInternals.LaidOutBlockCount - before) / Keystrokes;
    }

    /// <summary>Measures how often typing and the layout after it build the text of the document.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The builds for all the keystrokes.</returns>
    private static long PlainTextBuildsPerKeystroke(int paragraphs)
    {
        var box = CreateWarm(paragraphs, static box => Type(box, "x"));
        var before = FlowInternals.PlainTextBuildCount;
        for (var index = 0; index < Keystrokes; index++)
        {
            Type(box, "x");
            LayOut(box);
        }

        return FlowInternals.PlainTextBuildCount - before;
    }

    /// <summary>Measures what a keystroke and the layout after it allocate.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="keystroke">The keystroke.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedPerKeystroke(int paragraphs, Action<RichTextBox> keystroke)
    {
        var box = CreateWarm(paragraphs, keystroke);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Keystrokes; index++)
        {
            keystroke(box);
            LayOut(box);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }
}
