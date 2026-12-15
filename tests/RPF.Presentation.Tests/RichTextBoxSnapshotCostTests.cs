// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxEditScript;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that the topology snapshot that an edit captures shares what the edit did not change: what a keystroke allocates grows little with the number of paragraphs,
/// and the snapshot built from the one before the edit equals the one that is built from nothing.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxSnapshotCostTests
{
    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of paragraphs of the mixed document.</summary>
    private const int MixedParagraphs = 12;

    /// <summary>The index of the paragraph after which the mixed document holds a list.</summary>
    private const int ListAfter = 5;

    /// <summary>Every how many paragraphs of the mixed document one holds formatting and a line break.</summary>
    private const int FormattedEvery = 3;

    /// <summary>The number of keystrokes before the measured ones.</summary>
    private const int WarmUps = 2;

    /// <summary>The number of keystrokes that the cost is measured over.</summary>
    private const int Keystrokes = 4;

    /// <summary>How many times more a keystroke may allocate in the long document than in the short one, which has a quarter of its paragraphs.</summary>
    private const double GrowthBudget = 1.5;

    /// <summary>The width of the editors, which holds a paragraph on one line.</summary>
    private const double ViewWidth = 400;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The name of the snapshot type.</summary>
    private const string SnapshotType = "System.Windows.Documents.TextSymbolSnapshot";

    /// <summary>The steps of the equivalence test, which make every kind of edit.</summary>
    private static readonly (string Name, string Script)[] Steps =
    [
        ("type", "type x"),
        ("type again", "type yz"),
        ("enter", "at 5 6 Return"),
        ("enter at end", "end 8 Return"),
        ("enter at start", "at 3 0 Return"),
        ("backspace join", "at 4 0 Back"),
        ("delete join", "end 6 Delete"),
        ("backspace", "at 7 4 Back"),
        ("delete across", "select 2 3 4 5;key Delete"),
        ("type over", "select 9 1 9 6;type Q"),
        ("undo", "undo"),
        ("undo again", "undo"),
        ("redo", "redo"),
        ("type in span", "place 1 2;type s"),
        ("type in last", "place last 2;type z"),
        ("type in first", "place 0 2;type f"),
    ];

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

    /// <summary>Typing allocates about the same in a long document as in a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAllocationGrowsLittleWithTheDocument()
    {
        var shortBytes = AllocatedPerKeystroke(ShortDocument, "type x");
        var longBytes = AllocatedPerKeystroke(LongDocument, "type x");

        await Assert.That((double)longBytes / shortBytes).IsLessThanOrEqualTo(GrowthBudget);
    }

    /// <summary>The snapshots that edits build from the one before them equal the ones that are built from nothing, after every kind of edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotsOfEditsEqualSnapshotsBuiltFromNothing()
    {
        var box = CreateMixedBox();
        var before = FlowInternals.IncrementalSymbolSnapshotCount;
        foreach (var (name, script) in Steps)
        {
            Perform(box, script, ViewWidth);
            await Assert.That(Describe(GetSnapshot(box.Document))).IsEqualTo(Describe(CreateSnapshot(box.Document))).Because(name);
        }

        await Assert.That(FlowInternals.IncrementalSymbolSnapshotCount).IsGreaterThan(before);
    }

    /// <summary>Gets the snapshot that the document holds.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The snapshot.</returns>
    private static object GetSnapshot(FlowDocument document) => typeof(FlowDocument).GetMethod("GetSymbolSnapshot", AnyMember)!.Invoke(document, null)!;

    /// <summary>Builds the snapshot of a document from all its blocks.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The snapshot.</returns>
    private static object CreateSnapshot(FlowDocument document) =>
        typeof(FlowDocument).Assembly.GetType(SnapshotType)!.GetMethod("Create", AnyMember)!.Invoke(null, [document])!;

    /// <summary>Describes everything that a snapshot answers.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The description.</returns>
    private static string Describe(object snapshot)
    {
        var type = snapshot.GetType();
        var count = (int)type.GetProperty("SymbolCount", AnyMember)!.GetValue(snapshot)!;
        var length = (int)type.GetProperty("Utf16Length", AnyMember)!.GetValue(snapshot)!;
        var context = type.GetMethod("GetPointerContext", AnyMember)!;
        var adjacent = type.GetMethod("GetAdjacentElement", AnyMember)!;
        var parent = type.GetMethod("GetParent", AnyMember)!;
        var utf16 = type.GetMethod("ToUtf16Offset", AnyMember)!;
        var builder = new StringBuilder();
        _ = builder.Append(CultureInfo.InvariantCulture, $"{count}/{length}/").AppendLine((string)type.GetMethod("GetPlainText", AnyMember)!.Invoke(snapshot, null)!);
        for (var offset = 0; offset <= count; offset++)
        {
            _ = builder.Append(CultureInfo.InvariantCulture, $"{offset}:{utf16.Invoke(snapshot, [offset])}:{Name(parent.Invoke(snapshot, [offset]))}");
            foreach (var direction in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
            {
                _ = builder.Append(CultureInfo.InvariantCulture, $":{context.Invoke(snapshot, [offset, direction])}:{Name(adjacent.Invoke(snapshot, [offset, direction]))}");
            }

            _ = builder.AppendLine();
        }

        return builder.ToString();
    }

    /// <summary>Gives the identity of an object by its type and its hash code.</summary>
    /// <param name="value">The object, or null.</param>
    /// <returns>The identity.</returns>
    private static string Name(object? value) => value is null ? "-" : $"{value.GetType().Name}#{RuntimeHelpers.GetHashCode(value)}";

    /// <summary>Creates a laid out editor of paragraphs with formatting, a line break and a list.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateMixedBox()
    {
        var box = CreateEmptyBox(FlowLayoutTestSupport.FontSize);
        for (var index = 0U; index < MixedParagraphs; index++)
        {
            var paragraph = new Paragraph(new Run(Line));
            if (index % FormattedEvery == 1)
            {
                paragraph.Inlines.Add(new Bold(new Run($" bold {index}")));
                paragraph.Inlines.Add(new LineBreak());
                paragraph.Inlines.Add(new Run("after the break"));
            }

            box.Document.Blocks.Add(paragraph);
            if (index == ListAfter)
            {
                var list = new List();
                list.ListItems.Add(new(new Paragraph(new Run("first item"))));
                list.ListItems.Add(new(new Paragraph(new Run("second item"))));
                box.Document.Blocks.Add(list);
            }
        }

        box.ClearUndo();
        Perform(box, "place 0 0", ViewWidth);
        return box;
    }

    /// <summary>Measures what a keystroke and the layout after it allocate.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="keystroke">The keystroke.</param>
    /// <returns>The allocated bytes of the current thread for one keystroke.</returns>
    private static long AllocatedPerKeystroke(int paragraphs, string keystroke)
    {
        var box = CreateBox(paragraphs, Line, ViewWidth);
        for (var warm = 0; warm < WarmUps; warm++)
        {
            Perform(box, keystroke, ViewWidth);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Keystrokes; index++)
        {
            Perform(box, keystroke, ViewWidth);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Keystrokes;
    }
}
