// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxEditScript;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that the keys that look up the paragraph of the caret cost what the paragraph costs: Backspace and Delete allocate about the same in a long document as in
/// a short one, the lookups of the paragraph allocate about the same, and a keystroke does not copy the typing formatting when there is none.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxStructuralKeyCostTests
{
    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The number of keystrokes before the measured ones.</summary>
    private const int WarmUps = 2;

    /// <summary>The number of keystrokes that the cost is measured over.</summary>
    private const int Keystrokes = 4;

    /// <summary>The number of lookups that the cost is measured over.</summary>
    private const int Lookups = 20;

    /// <summary>How many times more a keystroke may allocate in the long document than in the short one, which has a quarter of its paragraphs.</summary>
    private const double GrowthBudget = 1.5;

    /// <summary>The width of the editors, which holds a paragraph on one line.</summary>
    private const double ViewWidth = 400;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>The name of the Delete key.</summary>
    private const string DeleteKey = "Delete";

    /// <summary>The name of the Backspace key.</summary>
    private const string BackKey = "Back";

    /// <summary>The column inside the text of a paragraph that the keys are pressed at.</summary>
    private const int InsideText = 12;

    /// <summary>The column of the start of a paragraph.</summary>
    private const int AtStart = 0;

    /// <summary>Stands for the end of a paragraph instead of a column.</summary>
    private const int AtEnd = -1;

    /// <summary>The length of the separator between two paragraphs in the text of a document.</summary>
    private const int SeparatorLength = 2;

    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Backspace inside a paragraph allocates about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerKeystroke(ShortDocument, BackKey, InsideText);
        var longBytes = AllocatedPerKeystroke(LongDocument, BackKey, InsideText);

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>Delete inside a paragraph allocates about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerKeystroke(ShortDocument, DeleteKey, InsideText);
        var longBytes = AllocatedPerKeystroke(LongDocument, DeleteKey, InsideText);

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>Joining a paragraph with the next one with Delete at its end allocates about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteJoinAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerKeystroke(ShortDocument, DeleteKey, AtEnd);
        var longBytes = AllocatedPerKeystroke(LongDocument, DeleteKey, AtEnd);

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>Joining a paragraph with the previous one with Backspace at its start allocates about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceJoinAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerKeystroke(ShortDocument, BackKey, AtStart);
        var longBytes = AllocatedPerKeystroke(LongDocument, BackKey, AtStart);

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>Finding the paragraph of the caret and asking whether the caret is at its start allocate about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphLookupAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerLookup(ShortDocument);
        var longBytes = AllocatedPerLookup(LongDocument);

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>An editor without typing formatting remembers the same empty formatting for every selection change, which allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturingNoTypingFormattingAllocatesNothing()
    {
        var box = CreateBox(ShortDocument, Line, ViewWidth);
        var method = typeof(RichTextBox).GetMethod("CaptureTypingFormatting", AnyMember)!;
        var capture = method.CreateDelegate<Func<Dictionary<DependencyProperty, object?>>>(box);
        var first = capture();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var second = capture();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Measures what a key and the layout after it allocate.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="key">The key.</param>
    /// <param name="column">The column of the paragraph that the key is pressed at, or <see cref="AtEnd"/>.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedPerKeystroke(int paragraphs, string key, int column)
    {
        var box = CreateBox(paragraphs, Line, ViewWidth);
        var script = column == AtEnd ? $"end {paragraphs / Halves} {key}" : $"at {paragraphs / Halves} {column} {key}";
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Perform(box, script, ViewWidth);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Keystrokes; index++)
        {
            Perform(box, script, ViewWidth);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }

    /// <summary>Measures what the lookups of the paragraph of the caret allocate.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The allocated bytes of the current thread for one lookup of each kind.</returns>
    private static long AllocatedPerLookup(int paragraphs)
    {
        var document = new FlowDocument();
        for (var index = 0; index < paragraphs; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(Line)));
        }

        var lists = typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.TextEditorLists")!;
        var find = lists.GetMethod("FindParagraphs", AnyMember)!;
        var atStart = lists.GetMethod("IsAtParagraphStart", AnyMember)!;
        var offset = (paragraphs / Halves * (Line.Length + SeparatorLength)) + InsideText;
        object?[] findArguments = [document, offset, offset];
        object?[] startArguments = [document, offset];
        _ = find.Invoke(null, findArguments);
        _ = atStart.Invoke(null, startArguments);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Lookups; index++)
        {
            _ = find.Invoke(null, findArguments);
            _ = atStart.Invoke(null, startArguments);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Lookups;
    }
}
