// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies formatted document editing and keyboard navigation.</summary>
public sealed class RichTextBoxTests
{
    /// <summary>A two-character selection offset.</summary>
    private const int TwoTextUnits = 2;

    /// <summary>A three-character selection length.</summary>
    private const int ThreeTextUnits = 3;

    /// <summary>The first line indent that Tab at the start of a paragraph sets.</summary>
    private const double IndentationStep = 20;

    /// <summary>The end of the first sample text line.</summary>
    private const int FirstLineEndOffset = 5;

    /// <summary>Verifies typing replaces a selected portion of a formatted run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TypingReplacesSelectionAndUndoPreservesFormatting()
    {
        var run = new System.Windows.Documents.Run("abcdef") { FontWeight = FontWeights.Bold };
        var box = new RichTextBox(new(new System.Windows.Documents.Paragraph(run)));
        var document = box.Document;
        var selection = box.Selection;
        var heldStart = document.ContentStart;
        Select(box, 1, ThreeTextUnits);
        Insert(box, "X");
        var edited = Text(box);
        var canUndo = box.CanUndo;
        var undone = box.Undo();
        var restored = Text(box);
        var restoredWeight = new System.Windows.Documents.TextRange(box.Document.ContentStart, box.Document.ContentEnd).GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var redone = box.Redo();
        var repeated = Text(box);
        var sameDocument = ReferenceEquals(document, box.Document);
        var sameSelection = ReferenceEquals(selection, box.Selection);
        var heldPointerRemainsValid = heldStart.CompareTo(box.Document.ContentStart);
        await Assert.That(edited).IsEqualTo("aXef\r\n");
        await Assert.That(canUndo).IsTrue();
        await Assert.That(undone).IsTrue();
        await Assert.That(restored).IsEqualTo("abcdef\r\n");
        await Assert.That(restoredWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(redone).IsTrue();
        await Assert.That(repeated).IsEqualTo("aXef\r\n");
        await Assert.That(sameDocument).IsTrue();
        await Assert.That(sameSelection).IsTrue();
        await Assert.That(heldPointerRemainsValid).IsEqualTo(0);
    }

    /// <summary>Verifies caret formatting applies to future text input.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CollapsedSelectionFormattingAppliesToTypedText()
    {
        var box = new RichTextBox();
        box.Selection.ApplyPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty, FontWeights.Bold);
        Insert(box, "bold");
        box.SelectAll();
        var weight = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        await Assert.That(Text(box)).IsEqualTo("bold\r\n");
        await Assert.That(weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Verifies standard formatting shortcuts toggle future input and preserve undo state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FormattingShortcutsPreserveFutureTypingAcrossUndo()
    {
        var box = new RichTextBox();
        Press(box, System.Windows.Input.Key.B, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.I, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.U, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "styled");
        box.SelectAll();
        var bold = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var italic = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty);
        var underline = box.Selection.GetPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty) as TextDecorationCollection;
        var undone = box.Undo();
        Insert(box, "restored");
        box.SelectAll();
        var restoredBold = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        box.CaretPosition = box.Document.ContentEnd;
        Press(box, System.Windows.Input.Key.B, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.I, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.U, System.Windows.Input.ModifierKeys.Control);
        Insert(box, " plain");
        Select(box, "restored".Length, " plain".Length);
        var normal = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var normalStyle = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty);
        var noUnderline = box.Selection.GetPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty) as TextDecorationCollection;
        await Assert.That(bold).IsEqualTo(FontWeights.Bold);
        await Assert.That(italic).IsEqualTo(FontStyles.Italic);
        await Assert.That(underline?.Count).IsEqualTo(1);
        await Assert.That(undone).IsTrue();
        await Assert.That(restoredBold).IsEqualTo(FontWeights.Bold);
        await Assert.That(normal).IsEqualTo(FontWeights.Normal);
        await Assert.That(normalStyle).IsEqualTo(FontStyles.Normal);
        await Assert.That(noUnderline?.Count).IsEqualTo(0);
    }

    /// <summary>Verifies selected formatting is undoable and read-only shortcuts cannot format content.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SelectedFormattingIsUndoableAndReadOnlyFormattingIsBlocked()
    {
        var box = new RichTextBox();
        box.AppendText("format");
        box.SelectAll();
        Press(box, System.Windows.Input.Key.B, System.Windows.Input.ModifierKeys.Control);
        var bold = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var undone = box.Undo();
        box.SelectAll();
        var restored = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        box.IsReadOnly = true;
        Press(box, System.Windows.Input.Key.B, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.I, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.U, System.Windows.Input.ModifierKeys.Control);
        var protectedWeight = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        await Assert.That(bold).IsEqualTo(FontWeights.Bold);
        await Assert.That(undone).IsTrue();
        await Assert.That(restored).IsEqualTo(FontWeights.Normal);
        await Assert.That(protectedWeight).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>Verifies navigating away from a formatted caret adopts the destination run format.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NavigationResetsPendingTypingFormatting()
    {
        var box = new RichTextBox();
        box.AppendText("normal");
        box.CaretPosition = box.Document.ContentEnd;
        Press(box, System.Windows.Input.Key.B, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "bold");
        Press(box, System.Windows.Input.Key.Home, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "plain");
        Select(box, 0, "plain".Length);
        var beginning = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        Select(box, "plainnormal".Length, "bold".Length);
        var end = box.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        await Assert.That(beginning).IsEqualTo(FontWeights.Normal);
        await Assert.That(end).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Verifies decoration snapshots are independent and underline retains other decorations.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DecorationHistoryIsIndependentAndUnderlineRetainsStrikethrough()
    {
        const double customOffset = 2;
        var decorations = TextDecorations.Strikethrough.Clone();
        decorations[0].PenOffset = customOffset;
        decorations[0].PenOffsetUnit = TextDecorationUnit.Pixel;
        decorations[0].Pen = new(Brushes.Red, customOffset);
        var box = new RichTextBox();
        box.Selection.ApplyPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty, decorations);
        Press(box, System.Windows.Input.Key.U, System.Windows.Input.ModifierKeys.Control);
        var combined = box.Selection.GetPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty) as TextDecorationCollection;
        Insert(box, "a");
        combined?.Clear();
        var undone = box.Undo();
        Insert(box, "b");
        box.SelectAll();
        var preserved = box.Selection.GetPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty) as TextDecorationCollection;
        Press(box, System.Windows.Input.Key.U, System.Windows.Input.ModifierKeys.Control);
        var remaining = box.Selection.GetPropertyValue(System.Windows.Documents.Inline.TextDecorationsProperty) as TextDecorationCollection;
        var remainingLocation = remaining?.FirstOrDefault()?.Location;
        await Assert.That(undone).IsTrue();
        await Assert.That(preserved?.Count).IsEqualTo(TextDecorations.Strikethrough.Count + TextDecorations.Underline.Count);
        await Assert.That(remaining?.Count).IsEqualTo(1);
        await Assert.That(remainingLocation).IsEqualTo(TextDecorationLocation.Strikethrough);
        await Assert.That(remaining?[0].PenOffset).IsEqualTo(customOffset);
        await Assert.That(remaining?[0].PenOffsetUnit).IsEqualTo(TextDecorationUnit.Pixel);
        await Assert.That(remaining?[0].Pen?.Thickness).IsEqualTo(customOffset);
    }

    /// <summary>Verifies selection and deletion never split grapheme clusters.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CaretAndDeletionPreserveEmojiAndCombiningSequences()
    {
        const string emoji = "👨‍👩‍👧‍👦";
        var box = new RichTextBox();
        box.AppendText($"a{emoji}e\u0301z");
        var run = (System.Windows.Documents.Run)((System.Windows.Documents.Paragraph)box.Document.Blocks[0]).Inlines[0];
        box.CaretPosition = run.ContentStart.GetPositionAtOffset(TwoTextUnits)!;
        var safeCaret = box.CaretPosition.CompareTo(Pointer(box, 1));
        Press(box, System.Windows.Input.Key.Right);
        Press(box, System.Windows.Input.Key.Delete);
        var deletedCombining = Text(box);
        Press(box, System.Windows.Input.Key.Back);
        var deletedEmoji = Text(box);
        await Assert.That(safeCaret).IsEqualTo(0);
        await Assert.That(deletedCombining).IsEqualTo($"a{emoji}z\r\n");
        await Assert.That(deletedEmoji).IsEqualTo("az\r\n");
    }

    /// <summary>Verifies public selection ranges expand to safe text-element boundaries.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PublicSelectionDoesNotSplitSurrogatePairs()
    {
        var box = new RichTextBox();
        box.AppendText("a😀b");
        var run = (System.Windows.Documents.Run)((System.Windows.Documents.Paragraph)box.Document.Blocks[0]).Inlines[0];
        box.Selection.Select(run.ContentStart.GetPositionAtOffset(TwoTextUnits)!, run.ContentStart.GetPositionAtOffset(ThreeTextUnits)!);
        var selected = box.Selection.Text;
        Insert(box, "x");
        var replaced = Text(box);
        await Assert.That(selected).IsEqualTo(string.Empty);
        await Assert.That(replaced).IsEqualTo("a😀xb\r\n");
    }

    /// <summary>Verifies read-only text input, deletion, clipboard edits and undo are prevented.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadOnlyBlocksUserEditsButAllowsSelection()
    {
        var box = new RichTextBox();
        box.AppendText("safe");
        box.IsReadOnly = true;
        Press(box, System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "changed");
        Press(box, System.Windows.Input.Key.Back);
        Press(box, System.Windows.Input.Key.Delete);
        Press(box, System.Windows.Input.Key.Return);
        box.Cut();
        box.Paste();
        var undone = box.Undo();
        var text = Text(box);
        var selected = box.Selection.Text;
        await Assert.That(text).IsEqualTo("safe\r\n");
        await Assert.That(selected).IsEqualTo("safe\r\n");
        await Assert.That(undone).IsFalse();
    }

    /// <summary>Verifies unaccepted tab and paragraph input remain unhandled, and that Tab at the start of a paragraph indents it as in WPF.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AcceptsReturnAndTabControlInput()
    {
        var box = new RichTextBox { AcceptsReturn = false };
        var ignored = new System.Windows.Input.TextCompositionEventArgs("\r\n\t") { RoutedEvent = UIElement.TextInputEvent };
        box.RaiseEvent(ignored);
        Insert(box, "a\r\nb\tc");
        var filtered = Text(box);
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        Press(box, System.Windows.Input.Key.Return);
        Press(box, System.Windows.Input.Key.Tab);
        var accepted = Text(box);
        await Assert.That(ignored.Handled).IsFalse();
        await Assert.That(filtered).IsEqualTo("abc\r\n");
        await Assert.That(accepted).IsEqualTo("abc\r\n\r\n");
        await Assert.That(((System.Windows.Documents.Paragraph)box.Document.Blocks[1]).TextIndent).IsEqualTo(IndentationStep);
    }

    /// <summary>Verifies normalized paragraph delimiters advance the caret past inserted content.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LineFeedInputPlacesCaretAfterNormalizedParagraphs()
    {
        var box = new RichTextBox();
        Insert(box, "a\nb");
        Insert(box, "x");
        var text = Text(box);
        var beforeCaret = new System.Windows.Documents.TextRange(box.Document.ContentStart, box.CaretPosition).Text;
        await Assert.That(text).IsEqualTo("a\r\nbx\r\n");
        await Assert.That(beforeCaret).IsEqualTo("a\r\nbx");
    }

    /// <summary>Verifies selection collapse, shift extension and document navigation.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task KeyboardNavigationCollapsesAndExtendsSelection()
    {
        var box = new RichTextBox();
        box.AppendText("abc\r\nxyz");
        Select(box, 1, TwoTextUnits);
        Press(box, System.Windows.Input.Key.Left);
        var left = box.CaretPosition.CompareTo(Pointer(box, 1));
        Press(box, System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.Shift);
        var extended = box.Selection.Text;
        Press(box, System.Windows.Input.Key.Right);
        var collapsed = box.Selection.IsEmpty;
        Press(box, System.Windows.Input.Key.Home, System.Windows.Input.ModifierKeys.Control);
        Press(box, System.Windows.Input.Key.Down);
        var down = box.CaretPosition.CompareTo(Pointer(box, FirstLineEndOffset));
        Press(box, System.Windows.Input.Key.Up);
        var up = box.CaretPosition.CompareTo(Pointer(box, 0));
        Press(box, System.Windows.Input.Key.End, System.Windows.Input.ModifierKeys.Control);
        var end = box.CaretPosition.CompareTo(Pointer(box, Text(box).Length - "\r\n".Length));
        Press(box, System.Windows.Input.Key.Home);
        var home = box.CaretPosition.CompareTo(Pointer(box, FirstLineEndOffset));
        Press(box, System.Windows.Input.Key.End);
        var lineEnd = box.CaretPosition.CompareTo(Pointer(box, Text(box).Length - "\r\n".Length));
        await Assert.That(left).IsEqualTo(0);
        await Assert.That(extended).IsEqualTo("b");
        await Assert.That(collapsed).IsTrue();
        await Assert.That(down).IsEqualTo(0);
        await Assert.That(up).IsEqualTo(0);
        await Assert.That(end).IsEqualTo(0);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(lineEnd).IsEqualTo(0);
    }

    /// <summary>Verifies undo shortcuts, redo invalidation and history clearing.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task HistoryShortcutsAndNewEditInvalidateRedo()
    {
        var box = new RichTextBox();
        Insert(box, "a");
        Insert(box, "b");
        Press(box, System.Windows.Input.Key.Z, System.Windows.Input.ModifierKeys.Control);
        var firstUndo = Text(box);
        Press(box, System.Windows.Input.Key.Z, System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift);
        var firstRedo = Text(box);
        Press(box, System.Windows.Input.Key.Z, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "c");
        var canRedo = box.CanRedo;
        box.ClearUndo();
        var undoEmpty = box.Undo();
        var redoEmpty = box.Redo();
        var edited = Text(box);
        await Assert.That(firstUndo).IsEqualTo("a\r\n");
        await Assert.That(firstRedo).IsEqualTo("ab\r\n");
        await Assert.That(edited).IsEqualTo("ac\r\n");
        await Assert.That(canRedo).IsFalse();
        await Assert.That(undoEmpty).IsFalse();
        await Assert.That(redoEmpty).IsFalse();
    }

    /// <summary>Verifies document replacement resets selection/history and detaches old changes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DocumentReplacementDetachesPreviousDocument()
    {
        var box = new RichTextBox();
        box.AppendText("before");
        var previous = box.Document;
        var replacement = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("after")));
        box.Document = replacement;
        box.Document = replacement;
        var changes = 0;
        box.TextChanged += (_, _) => changes++;
        new System.Windows.Documents.TextRange(previous.ContentStart, previous.ContentEnd).Text = "detached";
        var historyEmpty = box.CanUndo;
        new System.Windows.Documents.TextRange(replacement.ContentStart, replacement.ContentEnd).Text = "connected";
        var text = Text(box);
        await Assert.That(historyEmpty).IsFalse();
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(text).IsEqualTo("connected\r\n");
    }

    /// <summary>Verifies invalid document pointers are rejected.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CaretRejectsPointersFromAnotherDocument()
    {
        var box = new RichTextBox();
        var other = new System.Windows.Documents.FlowDocument();
        await Assert.That(() => box.CaretPosition = other.ContentStart).Throws<ArgumentException>();
        await Assert.That(() => box.AppendText(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies document serialization distinguishes implicit empty content.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SerializationDistinguishesImplicitAndExplicitDocuments()
    {
        var implicitBox = new RichTextBox(null);
        var implicitEmpty = implicitBox.ShouldSerializeDocument();
        implicitBox.AppendText("content");
        var meaningful = implicitBox.ShouldSerializeDocument();
        var undone = implicitBox.Undo();
        var implicitRestored = implicitBox.ShouldSerializeDocument();
        implicitBox.Document = new();
        var explicitEmpty = implicitBox.ShouldSerializeDocument();
        var documentEnabled = implicitBox.IsDocumentEnabled;
        implicitBox.IsDocumentEnabled = true;
        var enabled = implicitBox.IsDocumentEnabled;
        await Assert.That(implicitEmpty).IsFalse();
        await Assert.That(meaningful).IsTrue();
        await Assert.That(undone).IsTrue();
        await Assert.That(implicitRestored).IsFalse();
        await Assert.That(explicitEmpty).IsTrue();
        await Assert.That(documentEnabled).IsFalse();
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>Verifies boundary deletion and unrecognized keys do not alter the document.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task BoundaryDeletionAndUnrecognizedKeysDoNotEdit()
    {
        var box = new RichTextBox();
        Press(box, System.Windows.Input.Key.Back);
        Press(box, System.Windows.Input.Key.Delete);
        var escape = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(escape);
        var escapeControl = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape, System.Windows.Input.ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(escapeControl);
        await Assert.That(box.CanUndo).IsFalse();
        await Assert.That(escape.Handled).IsFalse();
        await Assert.That(escapeControl.Handled).IsFalse();
    }

    /// <summary>Verifies undo preserves inherited formatting rather than creating local values.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task UndoPreservesLocalFormattingAndDocumentInheritance()
    {
        var original = new System.Windows.Documents.Run("inherited");
        var document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(original));
        var box = new RichTextBox(document);
        document.FontWeight = FontWeights.Bold;
        var undone = box.Undo();
        var paragraph = (System.Windows.Documents.Paragraph)document.Blocks[0];
        var restored = (System.Windows.Documents.Run)paragraph.Inlines[0];
        var documentLocal = document.HasLocalValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var runLocal = restored.HasLocalValue(System.Windows.Documents.TextElement.FontWeightProperty);
        document.FontWeight = FontWeights.Bold;
        var inherited = restored.FontWeight;
        await Assert.That(undone).IsTrue();
        await Assert.That(documentLocal).IsFalse();
        await Assert.That(runLocal).IsFalse();
        await Assert.That(inherited).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Reads the complete document text.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text.</returns>
    private static string Text(RichTextBox box) => new System.Windows.Documents.TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

    /// <summary>Creates an offset pointer.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>The pointer.</returns>
    private static System.Windows.Documents.TextPointer Pointer(RichTextBox box, int offset)
    {
        return DocumentTextPositions.AtTextOffset(box.Document, offset);
    }

    /// <summary>Selects a document interval.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="start">The start offset.</param>
    /// <param name="length">The selected length.</param>
    private static void Select(RichTextBox box, int start, int length) => box.Selection.Select(Pointer(box, start), Pointer(box, start + length));

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(
        RichTextBox box,
        System.Windows.Input.Key key,
        System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None)
    {
        box.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, modifiers)
        {
            RoutedEvent = UIElement.KeyDownEvent,
        });
    }

    /// <summary>Dispatches committed text.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The inserted text.</param>
    private static void Insert(RichTextBox box, string text) => box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });
}
