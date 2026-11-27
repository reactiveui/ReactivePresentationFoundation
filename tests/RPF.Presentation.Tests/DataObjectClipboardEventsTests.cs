// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Copying, SettingData and Pasting events of the text editors, and the clipboard ownership members.</summary>
[NotInParallel]
public sealed class DataObjectClipboardEventsTests
{
    /// <summary>The text the editors copy and paste.</summary>
    private const string Sample = "sample";

    /// <summary>The text that a cancelled command must leave on the clipboard.</summary>
    private const string Before = "before";

    /// <summary>The text that a Pasting handler substitutes.</summary>
    private const string Replaced = "replaced";

    /// <summary>A PNG of one pixel.</summary>
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>Copies every format of a rich text box when no handler cancels.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task RichCopyPublishesEveryFormat()
    {
        _ = InMemoryClipboardBackend.Install();
        var box = SelectedBox();
        box.Copy();
        var formats = Clipboard.GetDataObject().GetFormats(false);
        await Assert.That(formats.Contains(DataFormats.UnicodeText)).IsTrue();
        await Assert.That(formats.Contains(DataFormats.Xaml)).IsTrue();
        await Assert.That(formats.Contains(DataFormats.Rtf)).IsTrue();
    }

    /// <summary>Leaves the clipboard unchanged when a Copying handler cancels, and keeps the text when a cut is cancelled.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CancellingCopyingLeavesClipboardAndTextAlone()
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetText(Before);
        var box = SelectedBox();
        DataObject.AddCopyingHandler(box, static (_, e) => e.CancelCommand());
        box.Copy();
        box.Cut();
        await Assert.That(Clipboard.GetText()).IsEqualTo(Before);
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).Contains(Sample);
    }

    /// <summary>Skips a format whose SettingData event is cancelled, and tells the handler the format name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CancellingSettingDataSkipsTheFormat()
    {
        _ = InMemoryClipboardBackend.Install();
        var box = SelectedBox();
        var seen = new List<string>();
        DataObject.AddSettingDataHandler(box, (_, e) =>
        {
            seen.Add(e.Format);
            if (e.Format != DataFormats.Rtf && e.Format != DataFormats.Html)
            {
                return;
            }

            e.CancelCommand();
        });
        box.Copy();
        var formats = Clipboard.GetDataObject().GetFormats(false);
        await Assert.That(formats.Contains(DataFormats.Rtf)).IsFalse();
        await Assert.That(formats.Contains(DataFormats.Html)).IsFalse();
        await Assert.That(formats.Contains(DataFormats.Xaml)).IsTrue();
        await Assert.That(seen.Contains(DataFormats.Rtf)).IsTrue();
    }

    /// <summary>Does not paste when a Pasting handler cancels.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CancellingPastingInsertsNothing()
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetText(Sample);
        var box = new RichTextBox();
        DataObject.AddPastingHandler(box, static (_, e) => e.CancelCommand());
        box.Paste();
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.Contains(Sample, StringComparison.Ordinal)).IsFalse();
        var text = new TextBox();
        DataObject.AddPastingHandler(text, static (_, e) => e.CancelCommand());
        text.Paste();
        await Assert.That(text.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Pastes the data object a Pasting handler substitutes.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task PastingHandlerCanSubstituteTheData()
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetText(Sample);
        var box = new RichTextBox();
        DataObject.AddPastingHandler(box, static (_, e) => e.DataObject = new DataObject(DataFormats.UnicodeText, Replaced));
        box.Paste();
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).Contains(Replaced);
        var text = new TextBox();
        DataObject.AddPastingHandler(text, static (_, e) => e.DataObject = new DataObject(DataFormats.UnicodeText, Replaced));
        text.Paste();
        await Assert.That(text.Text).IsEqualTo(Replaced);
    }

    /// <summary>Raises the events of a plain text box and honours cancellation.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TextBoxRaisesCopyingAndSettingData()
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetText(Before);
        var box = new TextBox { Text = Sample };
        box.SelectAll();
        var formats = new List<string>();
        DataObject.AddSettingDataHandler(box, (_, e) => formats.Add(e.Format));
        box.Copy();
        await Assert.That(Clipboard.GetText()).IsEqualTo(Sample);
        await Assert.That(formats.Contains(DataFormats.UnicodeText)).IsTrue();
        Clipboard.SetText(Replaced);
        DataObject.AddCopyingHandler(box, static (_, e) => e.CancelCommand());
        box.Cut();
        await Assert.That(Clipboard.GetText()).IsEqualTo(Replaced);
        await Assert.That(box.Text).IsEqualTo(Sample);
    }

    /// <summary>Tracks the data object that was published as the current one until the clipboard changes.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task IsCurrentFollowsThePublishedData()
    {
        _ = InMemoryClipboardBackend.Install();
        var first = new DataObject(DataFormats.UnicodeText, "one");
        var second = new DataObject(DataFormats.UnicodeText, "two");
        Clipboard.SetDataObject(first);
        await Assert.That(Clipboard.IsCurrent(first)).IsTrue();
        await Assert.That(Clipboard.IsCurrent(second)).IsFalse();
        Clipboard.SetDataObject(second);
        await Assert.That(Clipboard.IsCurrent(first)).IsFalse();
        Clipboard.Clear();
        await Assert.That(Clipboard.IsCurrent(second)).IsFalse();
    }

    /// <summary>Publishes an image object and a file list through the clipboard helpers.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ClipboardHelpersPublishImagesAndFileLists()
    {
        _ = InMemoryClipboardBackend.Install();
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngBase64), 1, 1);
        Clipboard.SetImage(bitmap);
        await Assert.That(Clipboard.ContainsImage()).IsTrue();
        await Assert.That(Clipboard.GetImage()).IsEqualTo(bitmap);
        Clipboard.SetFileDropList(new StringCollection { "/tmp/x" });
        await Assert.That(Clipboard.ContainsFileDropList()).IsTrue();
        await Assert.That(Clipboard.GetFileDropList()[0]).IsEqualTo("/tmp/x");
    }

    /// <summary>Creates a rich text box with its content selected.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox SelectedBox()
    {
        var box = new RichTextBox(new FlowDocument(new Paragraph(new Run(Sample))));
        box.SelectAll();
        return box;
    }
}
