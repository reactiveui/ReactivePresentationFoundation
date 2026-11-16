// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/ClipboardProcessor.cs.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Ink;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Copies ink to and pastes ink, text and XAML from the clipboard in the order of the preferred formats.</summary>
/// <remarks>
/// Copying writes the strokes in ink serialized format and the selection, with its elements, as XAML that holds an ink canvas, as WPF does.
/// </remarks>
internal sealed class InkCanvasClipboard
{
    /// <summary>The name of the OEM text clipboard format.</summary>
    private const string OemTextFormat = "OEMText";

    /// <summary>The XAML namespace of the presentation elements.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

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

        MemoryStream stream = new();
        strokes.Save(stream);
        stream.Position = 0;
        dataObject.SetData(StrokeCollection.InkSerializedFormat, stream);
        return InkCanvasClipboardDataFormats.InkSerialized;
    }

    /// <summary>Writes a copy of every selected element as XAML inside an ink canvas element; the writer omits the children of a panel, so the wrapper is assembled as text.</summary>
    /// <param name="dataObject">The data to write to.</param>
    /// <param name="elements">The selected elements.</param>
    /// <param name="transform">The transform that moves the selection to the origin.</param>
    /// <param name="size">The size of the selection.</param>
    /// <returns>The formats that were written.</returns>
    internal static InkCanvasClipboardDataFormats CopyXaml(DataObject dataObject, IReadOnlyList<UIElement> elements, Matrix transform, Size size)
    {
        if (elements.Count == 0)
        {
            return InkCanvasClipboardDataFormats.None;
        }

        StringBuilder xaml = new();
        _ = xaml.Append(CultureInfo.InvariantCulture, $"<InkCanvas xmlns=\"{PresentationNamespace}\" Width=\"{size.Width}\" Height=\"{size.Height}\">");
        foreach (var element in elements)
        {
            var copy = CloneElement(element);
            MoveElement(element, copy, transform);
            _ = xaml.Append(XamlWriter.Save(copy));
        }

        _ = xaml.Append("</InkCanvas>");
        dataObject.SetData(DataFormats.Xaml, xaml.ToString());
        return InkCanvasClipboardDataFormats.Xaml;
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

    /// <summary>Makes a new instance of an element by writing it as XAML and loading it, because an element cannot be in two visual trees.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The new element.</returns>
    private static UIElement CloneElement(UIElement element)
    {
        using StringReader text = new(XamlWriter.Save(element));
        using var reader = System.Xml.XmlReader.Create(text);
        var copy = XamlReader.Load(reader, true) as UIElement ?? throw new InvalidOperationException("The element was not written as an element.");

        // The loader records where the markup came from; that is not part of the element and would be written again.
        copy.ClearValue(Navigation.BaseUriHelper.BaseUriProperty);
        copy.ClearValue(XmlAttributeProperties.XmlnsDictionaryProperty);
        return copy;
    }

    /// <summary>Gets the distance that an element is positioned by, which is the first of two distances that is set, or zero.</summary>
    /// <param name="near">The distance from the near side.</param>
    /// <param name="far">The distance from the far side.</param>
    /// <returns>The distance.</returns>
    private static double Anchor(double near, double far)
    {
        if (!double.IsNaN(near))
        {
            return near;
        }

        return double.IsNaN(far) ? 0 : far;
    }

    /// <summary>Gives the copy of an element the position of the element after a transform, keeping the sides that the element is anchored to.</summary>
    /// <param name="original">The element.</param>
    /// <param name="updated">The copy of the element.</param>
    /// <param name="transform">The transform of the position.</param>
    private static void MoveElement(UIElement original, UIElement updated, Matrix transform)
    {
        var left = InkCanvas.GetLeft(original);
        var top = InkCanvas.GetTop(original);
        var right = InkCanvas.GetRight(original);
        var bottom = InkCanvas.GetBottom(original);
        var margin = (original as FrameworkElement)?.Margin ?? default;
        Point position = new(Anchor(left, right), Anchor(top, bottom));
        var moved = transform.Transform(position);
        if (double.IsNaN(left) && !double.IsNaN(right))
        {
            InkCanvas.SetRight(updated, right - (moved.X - position.X));
        }
        else
        {
            InkCanvas.SetLeft(updated, moved.X - margin.Left);
        }

        if (double.IsNaN(top) && !double.IsNaN(bottom))
        {
            InkCanvas.SetBottom(updated, bottom - (moved.Y - position.Y));
        }
        else
        {
            InkCanvas.SetTop(updated, moved.Y - margin.Top);
        }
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
        InkCanvasClipboardFormat.InkSerializedFormat => dataObject.GetDataPresent(StrokeCollection.InkSerializedFormat, false),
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
        var stream = dataObject.GetData(StrokeCollection.InkSerializedFormat) switch
        {
            MemoryStream memory => new MemoryStream(memory.ToArray()),
            byte[] bytes => new MemoryStream(bytes),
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
        catch (ArgumentException)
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
