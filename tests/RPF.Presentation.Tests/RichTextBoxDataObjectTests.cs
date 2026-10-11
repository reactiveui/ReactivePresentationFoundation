// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the data object of a copy or cut as <c>TextEditorCopyPaste._CreateDataObject</c> of WPF 11.0.0 makes it, and that a paste reads each format back.</summary>
[NotInParallel]
public sealed class RichTextBoxDataObjectTests
{
    /// <summary>A PNG of one pixel.</summary>
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>The text of the copied content.</summary>
    private const string Sample = "hello";

    /// <summary>The number of formats of a copy of text.</summary>
    private const int MinimumFormats = 4;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The formats come in the order of WPF: Text, UnicodeText, RTF and XAML; the HTML format of RPF follows them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyPublishesTheFormatsInTheOrderOfWpf()
    {
        var box = SelectedBox();
        box.Copy();
        var formats = new List<string>(Clipboard.GetDataObject().GetFormats(false));

        await Assert.That(string.Join('|', formats)).IsEqualTo(string.Join('|', DataFormats.Text, DataFormats.UnicodeText, DataFormats.Rtf, DataFormats.Xaml, DataFormats.Html));
    }

    /// <summary>Content without images has no XAML package, as in WPF, which creates the package only when the content needs a container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentWithoutImagesHasNoXamlPackage()
    {
        var box = SelectedBox();
        box.Copy();

        await Assert.That(Clipboard.GetDataObject().GetDataPresent(DataFormats.XamlPackage, false)).IsFalse();
    }

    /// <summary>Content with an image has a XAML package in front of the RTF, and the package reads back with the image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentWithAnImageHasAXamlPackageInFrontOfTheRtf()
    {
        var source = ImageBox(out _);
        source.SelectAll();
        source.Copy();
        var data = Clipboard.GetDataObject();
        var formats = new List<string>(data.GetFormats(false));
        var target = new RichTextBox();
        Clipboard.SetDataObject(new DataObject(DataFormats.XamlPackage, data.GetData(DataFormats.XamlPackage, false)!));
        target.Paste();

        await Assert.That(formats.IndexOf(DataFormats.XamlPackage)).IsGreaterThanOrEqualTo(0);
        await Assert.That(formats.IndexOf(DataFormats.XamlPackage)).IsLessThan(formats.IndexOf(DataFormats.Rtf));
        await Assert.That(ContainsImage(target.Document)).IsTrue();
    }

    /// <summary>A selection of exactly one image also publishes the bitmap, as WPF adds a CF_BITMAP for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASingleImageAlsoPublishesABitmap()
    {
        var box = ImageBox(out var bitmap);
        var paragraph = (Paragraph)box.Document.Blocks.FirstBlock;
        var before = paragraph.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        box.Selection.Select(before, before.GetNextInsertionPosition(LogicalDirection.Forward)!);
        box.Copy();
        var data = Clipboard.GetDataObject();

        await Assert.That(data.GetDataPresent(DataFormats.Bitmap, false)).IsTrue();
        await Assert.That(data.GetData(DataFormats.Bitmap, false)).IsEqualTo(bitmap);
    }

    /// <summary>Content with text and an image does not publish a bitmap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextWithAnImagePublishesNoBitmap()
    {
        var box = ImageBox(out _);
        box.SelectAll();
        box.Copy();

        await Assert.That(Clipboard.GetDataObject().GetDataPresent(DataFormats.Bitmap, false)).IsFalse();
    }

    /// <summary>The plain text formats can be converted into each other, the markup formats cannot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheTextFormatsAreConverted()
    {
        var box = SelectedBox();
        box.Copy();
        var data = Clipboard.GetDataObject();

        await Assert.That(data.GetData(DataFormats.UnicodeText, true)).IsEqualTo(data.GetData(DataFormats.Text, true));
        await Assert.That(data.GetDataPresent(DataFormats.Xaml, true)).IsTrue();
        await Assert.That(data.GetDataPresent(DataFormats.Rtf, true)).IsTrue();
    }

    /// <summary>Cut publishes the same formats as copy and removes the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CutPublishesTheSameFormatsAndRemovesTheSelection()
    {
        var box = SelectedBox();
        box.Copy();
        var copied = string.Join('|', Clipboard.GetDataObject().GetFormats(false));
        Clipboard.Clear();
        box.SelectAll();
        box.Cut();

        await Assert.That(string.Join('|', Clipboard.GetDataObject().GetFormats(false))).IsEqualTo(copied);
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.Contains(Sample, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>The copying event for a copy says that no drag is running, and its handlers see the data object with every format in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCopyingEventSeesTheCompleteDataObject()
    {
        var box = SelectedBox();
        var isDragDrop = true;
        var count = 0;
        DataObject.AddCopyingHandler(box, (_, e) =>
        {
            isDragDrop = e.IsDragDrop;
            count = e.DataObject.GetFormats(false).Length;
        });
        box.Copy();

        await Assert.That(isDragDrop).IsFalse();
        await Assert.That(count).IsGreaterThanOrEqualTo(MinimumFormats);
    }

    /// <summary>Each format that a copy publishes reads back by itself, so a paste from other applications that offer only one of them works.</summary>
    /// <param name="format">The only format that the clipboard holds.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Xaml")]
    [Arguments("Rich Text Format")]
    [Arguments("HTML Format")]
    [Arguments("UnicodeText")]
    [Arguments("Text")]
    public async Task EachFormatReadsBackByItself(string format)
    {
        var source = BoldBox();
        source.SelectAll();
        source.Copy();
        var published = Clipboard.GetDataObject();
        Clipboard.SetDataObject(new DataObject(format, published.GetData(format, false)!, false));
        var target = new RichTextBox();
        target.Paste();
        var text = new TextRange(target.Document.ContentStart, target.Document.ContentEnd).Text;
        var rich = format is "Xaml" or "Rich Text Format" or "HTML Format";

        await Assert.That(text).Contains(Sample);
        await Assert.That(HasBold(target.Document)).IsEqualTo(rich);
    }

    /// <summary>Creates an editor with a text that is all selected.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox SelectedBox()
    {
        var box = Create(Document(TextParagraph(Sample)));
        box.SelectAll();
        return box;
    }

    /// <summary>Creates an editor with a bold text.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox BoldBox()
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(new Bold(new Run(Sample)));
        return Create(Document(paragraph));
    }

    /// <summary>Creates an editor with an image in front of a text.</summary>
    /// <param name="bitmap">The bitmap of the image.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox ImageBox(out BitmapSource bitmap)
    {
        bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngBase64), 1, 1);
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(new InlineUIContainer(new Image { Source = bitmap, Width = 1, Height = 1 }));
        paragraph.Inlines.Add(new Run("ab"));
        return Create(Document(paragraph));
    }

    /// <summary>Checks whether a document holds an image.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether an inline container with an image was found.</returns>
    private static bool ContainsImage(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is Paragraph paragraph)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline is InlineUIContainer { Child: Image })
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>Checks whether a document has bold text.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether a run is bold.</returns>
    private static bool HasBold(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is Paragraph paragraph && paragraph.Inlines.FirstInline is { } first && first.FontWeight == FontWeights.Bold)
            {
                return true;
            }
        }

        return false;
    }
}
