// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteContentControl.cs.
using System.Text;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

/// <summary>The text of a sticky note: the document of a rich text box, saved as base64 text of its XAML.</summary>
internal sealed class StickyNoteTextContent : IStickyNoteContent
{
    /// <summary>The rich text box that shows the text.</summary>
    private readonly RichTextBox _textBox;

    /// <summary>Initializes a new instance of the <see cref="StickyNoteTextContent"/> class.</summary>
    /// <param name="textBox">The rich text box.</param>
    internal StickyNoteTextContent(RichTextBox textBox)
    {
        _textBox = textBox;
        DataObject.AddPastingHandler(textBox, OnPastingDataObject);
    }

    /// <summary>Gets the rich text box that shows the text.</summary>
    public FrameworkElement InnerControl => _textBox;

    /// <summary>Gets the type of the content, which is text.</summary>
    public StickyNoteType Type => StickyNoteType.Text;

    /// <summary>Gets a value indicating whether the text box has no text.</summary>
    public bool IsEmpty => new TextRange(_textBox.Document.ContentStart, _textBox.Document.ContentEnd).IsEmpty;

    /// <summary>Saves the document of the text box as base64 text of its XAML.</summary>
    /// <param name="node">The node that receives the text.</param>
    public void Save(XmlNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        TextRange range = new(_textBox.Document.ContentStart, _textBox.Document.ContentEnd);
        if (range.IsEmpty)
        {
            return;
        }

        using MemoryStream buffer = new();
        range.Save(buffer, DataFormats.Xaml);
        if (buffer.Length > StickyNoteAnnotation.MaxBufferSize)
        {
            throw new InvalidOperationException("The note is too big to be saved.");
        }

        node.InnerText = Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>Shows the text that an XML node holds.</summary>
    /// <param name="node">The node.</param>
    public void Load(XmlNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        FlowDocument document = new();
        TextRange range = new(document.ContentStart, document.ContentEnd);
        using (MemoryStream buffer = new(Convert.FromBase64String(node.InnerText)))
        {
            range.Load(buffer, DataFormats.Xaml);
        }

        _textBox.Document = document;
    }

    /// <summary>Removes the text.</summary>
    public void Clear() => _textBox.Document = new(new Paragraph(new Run()));

    /// <summary>Restricts what a paste or a drop brings into the note: RTF becomes XAML, images that stand alone are refused, and XAML is preferred over a XAML package.</summary>
    /// <param name="sender">The text box of the note.</param>
    /// <param name="e">The data that is about to be inserted.</param>
    private static void OnPastingDataObject(object sender, DataObjectPastingEventArgs e)
    {
        var format = e.FormatToApply;
        if (format == DataFormats.Rtf)
        {
            ConvertRtfToXaml(e);
            return;
        }

        if (format == DataFormats.Bitmap || format == DataFormats.EnhancedMetafile || format == DataFormats.MetafilePicture || format == DataFormats.Tiff)
        {
            e.CancelCommand();
            return;
        }

        if (format != DataFormats.XamlPackage || !e.DataObject.GetDataPresent(DataFormats.Xaml))
        {
            return;
        }

        e.FormatToApply = DataFormats.Xaml;
    }

    /// <summary>Loads the RTF of the data, saves it as XAML and makes that the data that is inserted.</summary>
    /// <param name="e">The data that is about to be inserted.</param>
    private static void ConvertRtfToXaml(DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.Rtf) is not string rtf)
        {
            return;
        }

        FlowDocument document = new();
        TextRange range = new(document.ContentStart, document.ContentEnd);
        using (MemoryStream data = new(Encoding.UTF8.GetBytes(rtf)))
        {
            range.Load(data, DataFormats.Rtf);
        }

        using MemoryStream buffer = new();
        range.Save(buffer, DataFormats.Xaml);
        DataObject dataObject = new();
        dataObject.SetData(DataFormats.Xaml, Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
        e.DataObject = dataObject;
        e.FormatToApply = DataFormats.Xaml;
    }
}
