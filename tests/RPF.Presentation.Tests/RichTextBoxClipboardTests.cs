// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies editor clipboard commands using a deterministic clipboard transport.</summary>
[NotInParallel]
public sealed class RichTextBoxClipboardTests
{
    /// <summary>The copied text shared by the clipboard command assertions.</summary>
    private const string ClipboardText = "clipboard";

    /// <summary>The filtered paragraph text including its terminal delimiter.</summary>
    private const string FilteredText = "abc\r\n";

    /// <summary>Copies a full list with rich XAML while retaining text and RTF representations.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FullListCopyPreservesRichStructure()
    {
        Clipboard.Backend = new EditorClipboard();
        var list = new System.Windows.Documents.List(new System.Windows.Documents.ListItem(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(ClipboardText))))
        {
            MarkerStyle = TextMarkerStyle.None,
        };
        var source = new RichTextBox(new System.Windows.Documents.FlowDocument(list));
        source.SelectAll();
        source.Copy();
        var data = Clipboard.GetDataObject();
        var xaml = (string)data.GetData(DataFormats.Xaml, false)!;
        var rtf = (string)data.GetData(DataFormats.Rtf, false)!;
        await Assert.That(xaml).Contains("<List");
        await Assert.That(rtf).Contains(ClipboardText);
        await Assert.That(Clipboard.GetText()).Contains(ClipboardText);
    }

    /// <summary>Verifies copy, cut, paste and redo shortcuts share the clipboard.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClipboardShortcutsCopyCutPasteAndRestoreEdits()
    {
        Clipboard.Backend = new EditorClipboard();
        var box = new RichTextBox();
        box.Copy();
        box.Cut();
        box.Paste();
        box.AppendText(ClipboardText);
        box.SelectAll();
        Press(box, System.Windows.Input.Key.C);
        var copied = Clipboard.GetText();
        Press(box, System.Windows.Input.Key.X);
        var cut = Text(box);
        Press(box, System.Windows.Input.Key.V);
        var pasted = Text(box);
        Press(box, System.Windows.Input.Key.Z);
        var undone = Text(box);
        Press(box, System.Windows.Input.Key.Y);
        var redone = Text(box);
        await Assert.That(copied).IsEqualTo($"{ClipboardText}\r\n");
        await Assert.That(cut).IsEqualTo(string.Empty);
        await Assert.That(pasted).IsEqualTo($"{ClipboardText}\r\n");
        await Assert.That(undone).IsEqualTo(string.Empty);
        await Assert.That(redone).IsEqualTo($"{ClipboardText}\r\n");
    }

    /// <summary>Copy and cut ask for data that outlives the process only where the platform can keep it.</summary>
    /// <param name="rich">Whether the editor is a rich text box.</param>
    /// <param name="cut">Whether the text is cut instead of copied.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CopyAndCutPersistOnlyWhereThePlatformCan(bool rich, bool cut)
    {
        var backend = InMemoryClipboardBackend.Install();
        TextBoxBase box = rich ? new RichTextBox() : new TextBox();
        box.AppendText(ClipboardText);
        box.SelectAll();
        if (cut)
        {
            box.Cut();
        }
        else
        {
            box.Copy();
        }

        await Assert.That(Clipboard.GetText()).StartsWith(ClipboardText);
        await Assert.That(backend.Persisted).IsEqualTo(!OperatingSystem.IsLinux());
    }

    /// <summary>Verifies pasted text honors tab and return acceptance.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PasteFiltersInputAndReadOnlyCopyRetainsSelection()
    {
        Clipboard.Backend = new EditorClipboard();
        Clipboard.SetText("a\r\nb\tc");
        var box = new RichTextBox { AcceptsReturn = false };
        box.Paste();
        var filtered = Text(box);
        box.SelectAll();
        box.IsReadOnly = true;
        Press(box, System.Windows.Input.Key.C);
        var readOnlyCopy = Clipboard.GetText();
        Clipboard.SetText("blocked");
        Press(box, System.Windows.Input.Key.X);
        Press(box, System.Windows.Input.Key.V);
        var protectedText = Text(box);
        var protectedClipboard = Clipboard.GetText();
        await Assert.That(filtered).IsEqualTo(FilteredText);
        await Assert.That(readOnlyCopy).IsEqualTo(FilteredText);
        await Assert.That(protectedText).IsEqualTo(FilteredText);
        await Assert.That(protectedClipboard).IsEqualTo("blocked");
    }

    /// <summary>Copies rich formatting and restores it through paste and undo; text without images has no XAML package, as WPF makes the package only for content with images.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FormattedClipboardPreservesSelectionAndHistory()
    {
        Clipboard.Backend = new EditorClipboard();
        var run = new System.Windows.Documents.Run("formatted") { FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic };
        var source = new RichTextBox(new(new System.Windows.Documents.Paragraph(run)));
        source.SelectAll();
        source.Copy();
        var formats = Clipboard.GetDataObject().GetFormats(false);
        var target = new RichTextBox();
        target.Paste();
        var pasted = Text(target);
        target.SelectAll();
        var weight = target.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty);
        var style = target.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty);
        var undone = target.Undo();
        var empty = Text(target);
        var redone = target.Redo();
        await Assert.That(formats.Contains(DataFormats.XamlPackage)).IsFalse();
        await Assert.That(formats.Contains(DataFormats.Rtf)).IsTrue();
        await Assert.That(formats.Contains(DataFormats.Html)).IsTrue();
        await Assert.That(pasted).IsEqualTo("formatted\r\n\r\n");
        await Assert.That(weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(style).IsEqualTo(FontStyles.Italic);
        await Assert.That(undone).IsTrue();
        await Assert.That(empty).IsEqualTo("\r\n");
        await Assert.That(redone).IsTrue();
        await Assert.That(Text(target)).IsEqualTo(pasted);
    }

    /// <summary>Inserts bitmap-only clipboard content and retains it through history.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BitmapClipboardPreservesImageAndUndo()
    {
        Clipboard.Backend = new EditorClipboard();
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==");
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(bytes, 1, 1);
        Clipboard.SetData(DataFormats.Bitmap, bitmap);
        var box = new RichTextBox();
        box.Paste();
        var paragraph = (System.Windows.Documents.Paragraph)box.Document.Blocks[0];
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        var container = (System.Windows.Documents.InlineUIContainer)paragraph.Inlines[0];
        var image = (Image)container.Child!;
        await Assert.That(image.Source).IsEqualTo(bitmap);
        await Assert.That(box.Undo()).IsTrue();
        await Assert.That(Text(box)).IsEqualTo("\r\n");
        await Assert.That(box.Redo()).IsTrue();
        var restored = (System.Windows.Documents.Paragraph)box.Document.Blocks[0];
        await Assert.That(restored.Inlines.Count).IsEqualTo(1);
        await Assert.That(restored.Inlines[0] is System.Windows.Documents.InlineUIContainer).IsTrue();
    }

    /// <summary>Reads document text.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The plain document text.</returns>
    private static string Text(RichTextBox box) => new System.Windows.Documents.TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

    /// <summary>Dispatches a clipboard or history shortcut.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The command key.</param>
    private static void Press(RichTextBox box, System.Windows.Input.Key key) =>
        box.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, System.Windows.Input.ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Stores test clipboard representations.</summary>
    private sealed class EditorClipboard : IClipboardBackend
    {
        /// <summary>Stores the published representations.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject(_data);

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = new DataObject(data);

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
