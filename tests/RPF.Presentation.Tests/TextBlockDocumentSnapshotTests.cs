// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks editor history without duplicating embedded visual ownership.</summary>
public sealed class TextBlockDocumentSnapshotTests
{
    /// <summary>The embedded visual width persisted by deleted-content history.</summary>
    private const double ChildWidth = 18;

    /// <summary>The inherited font size survives a text rebuild that flattens inline spans.</summary>
    private const double InheritedFontSize = 17;

    /// <summary>The smallest valid PNG fixture.</summary>
    private const string PngFixture = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>Construction and unrelated text history leave arbitrary embedded controls live.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorSnapshotsKeepTheOriginalInlineChildOwner()
    {
        var child = new SnapshotProbe();
        var container = new InlineUIContainer(child);
        var paragraph = new Paragraph(new Run("before"));
        paragraph.Inlines.Add(new Span(container) { FontSize = InheritedFontSize });
        paragraph.Inlines.Add(new Run("after"));
        var document = new FlowDocument(paragraph);
        var editor = new RichTextBox(document);

        await Assert.That(editor.Document).IsSameReferenceAs(document);
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        editor.AppendText("!");
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        await Assert.That(child.GetValue(TextElement.FontSizeProperty)).IsEqualTo(InheritedFontSize);
        await Assert.That(FindDocument(child)).IsSameReferenceAs(document);
        await Assert.That(editor.Undo()).IsTrue();
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        await Assert.That(child.GetValue(TextElement.FontSizeProperty)).IsEqualTo(InheritedFontSize);
        await Assert.That(FindDocument(child)).IsSameReferenceAs(document);
        await Assert.That(editor.Redo()).IsTrue();
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        await Assert.That(child.GetValue(TextElement.FontSizeProperty)).IsEqualTo(InheritedFontSize);
        await Assert.That(FindDocument(child)).IsSameReferenceAs(document);
    }

    /// <summary>Deleted-content undo recreates a visual without stealing the old owner's child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedInlineUndoRecreatesAnIndependentChild()
    {
        var child = new Border { Width = ChildWidth };
        var container = new InlineUIContainer(child);
        var editor = new RichTextBox(new FlowDocument(new Paragraph(container)));
        editor.SelectAll();
        editor.Selection.Text = string.Empty;

        await Assert.That(FindDocument(child)).IsNull();
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        await Assert.That(editor.Undo()).IsTrue();
        var restoredParagraph = (Paragraph)editor.Document.Blocks[0];
        var restoredInline = (InlineUIContainer)restoredParagraph.Inlines[0];
        var restoredChild = (Border)restoredInline.Child;
        await Assert.That(restoredChild).IsNotSameReferenceAs(child);
        await Assert.That(restoredChild.Parent).IsSameReferenceAs(restoredInline);
        await Assert.That(restoredChild.Width).IsEqualTo(ChildWidth);
        await Assert.That(child.Parent).IsSameReferenceAs(container);
        await Assert.That(editor.Redo()).IsTrue();
        await Assert.That(FindDocument(restoredChild)).IsNull();
        await Assert.That(editor.Undo()).IsTrue();
        var secondInline = (InlineUIContainer)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        await Assert.That(LogicalTreeHelper.GetParent(secondInline.Child)).IsSameReferenceAs(secondInline);
        await Assert.That(secondInline.Child).IsNotSameReferenceAs(restoredChild);
    }

    /// <summary>Independent packaged fragments keep the source visual's owner intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackagedFragmentCreatesIndependentInlineImageOwnership()
    {
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngFixture), 1, 1);
        var image = new Image { Source = bitmap, Width = ChildWidth };
        var container = new InlineUIContainer(image);
        var source = new FlowDocument(new Paragraph(container));
        await using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, DataFormats.XamlPackage);
        stream.Position = 0;
        var target = new FlowDocument();
        new TextRange(target.ContentStart, target.ContentEnd).Load(stream, DataFormats.XamlPackage);

        var restoredInline = (InlineUIContainer)((Paragraph)target.Blocks[0]).Inlines[0];
        var restoredImage = (Image)restoredInline.Child;
        await Assert.That(image.Parent).IsSameReferenceAs(container);
        await Assert.That(FindDocument(image)).IsSameReferenceAs(source);
        await Assert.That(restoredImage).IsNotSameReferenceAs(image);
        await Assert.That(restoredImage.Parent).IsSameReferenceAs(restoredInline);
        await Assert.That(FindDocument(restoredImage)).IsSameReferenceAs(target);
        await Assert.That(restoredImage.Width).IsEqualTo(ChildWidth);
        var restoredBitmap = (System.Windows.Media.Imaging.BitmapSource)restoredImage.Source!;
        await Assert.That(restoredBitmap.GetEncodedBytes()).IsEquivalentTo(bitmap.GetEncodedBytes());
    }

    /// <summary>Bitmap deletion history preserves independent encoded data and image configuration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedImageUndoPreservesIndependentBitmapData()
    {
        var bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(PngFixture), 1, 1);
        var image = new Image { Source = bitmap, Width = ChildWidth, Stretch = Stretch.None };
        var originalInline = new InlineUIContainer(image);
        var editor = new RichTextBox(new FlowDocument(new Paragraph(originalInline)));
        editor.SelectAll();
        editor.Selection.Text = string.Empty;
        await Assert.That(editor.Undo()).IsTrue();

        var restoredInline = (InlineUIContainer)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        var restoredImage = (Image)restoredInline.Child;
        var restoredBitmap = (System.Windows.Media.Imaging.BitmapSource)restoredImage.Source!;
        await Assert.That(image.Parent).IsSameReferenceAs(originalInline);
        await Assert.That(restoredImage).IsNotSameReferenceAs(image);
        await Assert.That(restoredImage.Parent).IsSameReferenceAs(restoredInline);
        await Assert.That(restoredBitmap).IsNotSameReferenceAs(bitmap);
        await Assert.That(restoredBitmap.GetEncodedBytes()).IsEquivalentTo(bitmap.GetEncodedBytes());
        await Assert.That(restoredImage.Width).IsEqualTo(ChildWidth);
        await Assert.That(restoredImage.Stretch).IsEqualTo(Stretch.None);
    }

    /// <summary>Finds the document through the same logical ownership links checked by inline guards.</summary>
    /// <param name="element">The embedded element.</param>
    /// <returns>The enclosing document, or null for detached content.</returns>
    private static FlowDocument? FindDocument(DependencyObject element)
    {
        for (DependencyObject? current = element; current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (current is FlowDocument document)
            {
                return document;
            }
        }

        return null;
    }

    /// <summary>A private control deliberately cannot be round-tripped by public XAML construction.</summary>
    private sealed class SnapshotProbe : Border;
}
