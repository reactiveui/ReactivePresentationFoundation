// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/ClipboardProcessor.cs.
using System.Runtime.InteropServices;
using System.Windows.Ink;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Copies ink to and pastes ink, text and XAML from the clipboard in the order of the preferred formats.</summary>
/// <remarks>
/// Copying writes ink serialized format only: RPF has no object graph serializer, so selected elements are not copied
/// and the XAML format is only pasted. RPF cannot read or write ink serialized format yet, so the strokes are also kept in the
/// process under a private clipboard format and can be pasted back by the process that copied them.
/// </remarks>
internal sealed class InkCanvasClipboard
{
    /// <summary>The name of the OEM text clipboard format.</summary>
    private const string OemTextFormat = "OEMText";

    /// <summary>The private clipboard format that identifies the strokes kept in the process.</summary>
    private const string ProcessFormat = "RPF.InkCanvas.Strokes";

    /// <summary>Guards <see cref="_processStrokes"/> and <see cref="_processId"/>.</summary>
    private static readonly Lock ProcessGate = new();

    /// <summary>The strokes of the latest copy that could not be written in ink serialized format.</summary>
    private static StrokeCollection? _processStrokes;

    /// <summary>The identifier published with the strokes of the latest copy.</summary>
    private static string? _processId;

    /// <summary>The formats tried when pasting, without duplicates.</summary>
    private List<InkCanvasClipboardFormat> _preferred = [InkCanvasClipboardFormat.InkSerializedFormat];

    /// <summary>Reads the clipboard.</summary>
    /// <returns>The clipboard content, or null when the clipboard cannot be read.</returns>
    internal static IDataObject? GetDataObject()
    {
        try
        {
            return Clipboard.GetDataObject();
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Writes data to the clipboard.</summary>
    /// <param name="data">The data to publish.</param>
    internal static void SetDataObject(DataObject data)
    {
        try
        {
            Clipboard.SetDataObject(data, true);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            // The clipboard is not available, so there is nothing to copy to.
        }
    }

    /// <summary>Writes the strokes in ink serialized format.</summary>
    /// <param name="dataObject">The data to write to.</param>
    /// <param name="strokes">The strokes, already ordered, cloned and moved to the origin.</param>
    /// <returns>The formats that were written.</returns>
    internal static InkCanvasClipboardDataFormats CopyStrokes(DataObject dataObject, StrokeCollection strokes)
    {
        if (strokes.Count == 0)
        {
            return InkCanvasClipboardDataFormats.None;
        }

        try
        {
            MemoryStream stream = new();
            strokes.Save(stream);
            stream.Position = 0;
            dataObject.SetData(StrokeCollection.InkSerializedFormat, stream);
        }
        catch (NotSupportedException)
        {
            var id = Guid.NewGuid().ToString("N");
            lock (ProcessGate)
            {
                _processStrokes = strokes.Clone();
                _processId = id;
            }

            dataObject.SetData(ProcessFormat, id);
        }

        return InkCanvasClipboardDataFormats.InkSerialized;
    }

    /// <summary>Gets a copy of the formats tried when pasting.</summary>
    /// <returns>The distinct formats in order.</returns>
    internal InkCanvasClipboardFormat[] GetPreferredFormats() => [.. _preferred];

    /// <summary>Sets the formats tried when pasting.</summary>
    /// <param name="formats">The requested formats.</param>
    internal void SetPreferredFormats(IEnumerable<InkCanvasClipboardFormat> formats) => _preferred = Validate(formats);

    /// <summary>Determines whether any preferred format can be pasted.</summary>
    /// <param name="dataObject">The clipboard content.</param>
    /// <returns>True when a preferred format is present.</returns>
    internal bool CheckDataFormats(IDataObject dataObject)
    {
        foreach (var format in _preferred)
        {
            if (CanPaste(format, dataObject))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the first preferred format that is present.</summary>
    /// <param name="dataObject">The clipboard content.</param>
    /// <param name="strokes">The pasted strokes.</param>
    /// <param name="elements">The pasted elements.</param>
    /// <returns>True when a preferred format was present.</returns>
    internal bool PasteData(IDataObject dataObject, out StrokeCollection strokes, out List<UIElement> elements)
    {
        strokes = [];
        elements = [];
        foreach (var format in _preferred)
        {
            if (!CanPaste(format, dataObject))
            {
                continue;
            }

            Read(format, dataObject, out strokes, out elements);
            return true;
        }

        return false;
    }

    /// <summary>Reads one format.</summary>
    /// <param name="format">The format.</param>
    /// <param name="dataObject">The clipboard content.</param>
    /// <param name="strokes">The pasted strokes.</param>
    /// <param name="elements">The pasted elements.</param>
    private static void Read(InkCanvasClipboardFormat format, IDataObject dataObject, out StrokeCollection strokes, out List<UIElement> elements)
    {
        strokes = [];
        elements = [];
        if (format == InkCanvasClipboardFormat.Xaml)
        {
            PasteXaml(dataObject, out strokes, out elements);
            return;
        }

        if (format == InkCanvasClipboardFormat.InkSerializedFormat)
        {
            strokes = PasteInk(dataObject);
            return;
        }

        PasteText(dataObject, elements);
    }

    /// <summary>Validates and copies a list of formats, dropping duplicates.</summary>
    /// <param name="formats">The requested formats.</param>
    /// <returns>The distinct formats in order.</returns>
    private static List<InkCanvasClipboardFormat> Validate(IEnumerable<InkCanvasClipboardFormat> formats)
    {
        ArgumentNullException.ThrowIfNull(formats);
        List<InkCanvasClipboardFormat> result = [];
        foreach (var format in formats)
        {
            if (!Enum.IsDefined(format))
            {
                throw new ArgumentException("The paste format is not defined.", nameof(formats));
            }

            if (!result.Contains(format))
            {
                result.Add(format);
            }
        }

        return result;
    }

    /// <summary>Determines whether the clipboard holds a format.</summary>
    /// <param name="format">The format.</param>
    /// <param name="dataObject">The clipboard content.</param>
    /// <returns>True when the format can be pasted.</returns>
    private static bool CanPaste(InkCanvasClipboardFormat format, IDataObject dataObject) => format switch
    {
        InkCanvasClipboardFormat.InkSerializedFormat => dataObject.GetDataPresent(StrokeCollection.InkSerializedFormat, false)
            || dataObject.GetDataPresent(ProcessFormat, false),
        InkCanvasClipboardFormat.Xaml => dataObject.GetDataPresent(DataFormats.Xaml, false),
        _ => dataObject.GetDataPresent(DataFormats.UnicodeText, false)
            || dataObject.GetDataPresent(DataFormats.Text, false)
            || dataObject.GetDataPresent(OemTextFormat, false),
    };

    /// <summary>Reads strokes from ink serialized format; unreadable data yields no strokes.</summary>
    /// <param name="dataObject">The clipboard content.</param>
    /// <returns>The strokes.</returns>
    private static StrokeCollection PasteInk(IDataObject dataObject)
    {
        if (dataObject.GetData(ProcessFormat) is string id)
        {
            lock (ProcessGate)
            {
                return id == _processId && _processStrokes is not null ? _processStrokes.Clone() : [];
            }
        }

        MemoryStream? stream = dataObject.GetData(StrokeCollection.InkSerializedFormat) switch
        {
            MemoryStream memory => memory,
            byte[] bytes => new(bytes),
            _ => null,
        };

        if (stream is null || stream == Stream.Null)
        {
            return [];
        }

        try
        {
            return new(stream);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return [];
        }
    }

    /// <summary>Reads text as a wrapping text box.</summary>
    /// <param name="dataObject">The clipboard content.</param>
    /// <param name="elements">The list receiving the text box.</param>
    private static void PasteText(IDataObject dataObject, List<UIElement> elements)
    {
        var text = dataObject.GetData(DataFormats.UnicodeText, true) as string;
        if (string.IsNullOrEmpty(text))
        {
            text = dataObject.GetData(DataFormats.Text, true) as string;
        }

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        elements.Add(new TextBox { Text = text, TextWrapping = TextWrapping.Wrap });
    }

    /// <summary>Reads XAML; a single ink canvas is taken apart into its strokes and children.</summary>
    /// <param name="dataObject">The clipboard content.</param>
    /// <param name="strokes">The pasted strokes.</param>
    /// <param name="elements">The pasted elements.</param>
    private static void PasteXaml(IDataObject dataObject, out StrokeCollection strokes, out List<UIElement> elements)
    {
        strokes = [];
        elements = [];
        var xaml = dataObject.GetData(DataFormats.Xaml) as string;
        if (string.IsNullOrEmpty(xaml))
        {
            return;
        }

        using StringReader text = new(xaml);
        using var reader = System.Xml.XmlReader.Create(text);
        if (XamlReader.Load(reader, true) is not UIElement element)
        {
            return;
        }

        if (element is not InkCanvas canvas)
        {
            elements.Add(element);
            return;
        }

        strokes = canvas.Strokes;
        foreach (UIElement child in canvas.Children)
        {
            elements.Add(child);
        }

        canvas.Children.Clear();
    }
}
