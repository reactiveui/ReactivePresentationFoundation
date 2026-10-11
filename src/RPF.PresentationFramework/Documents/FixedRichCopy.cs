// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorCopyPaste.cs.
using System.Text;

namespace System.Windows.Documents;

/// <summary>Makes the clipboard data of a selection of fixed pages: its text and, with the images, tables and lists it holds, the XAML package, XAML, RTF and HTML of its flow view.</summary>
internal static class FixedRichCopy
{
    /// <summary>Creates the data object of a selection.</summary>
    /// <param name="container">The text container of the document.</param>
    /// <param name="selection">The selection.</param>
    /// <returns>The data object, with the text of the selection and the rich formats of its flow view.</returns>
    internal static DataObject Create(FixedTextContainer container, FixedTextRange selection)
    {
        ArgumentNullException.ThrowIfNull(container);
        var span = container.GetSpan(selection);
        var text = container.GetText(span);
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, text, true);
        data.SetData(DataFormats.Text, text, true);
        if (FixedFlowDocumentBuilder.Build(container, span) is { } document)
        {
            AddRich(data, document);
        }

        return data;
    }

    /// <summary>Adds the rich formats of a flow document to a data object; a format that cannot be written, as the images of a host without a PNG encoder cannot, is left out.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="document">The flow view of the selection.</param>
    private static void AddRich(DataObject data, FlowDocument document)
    {
        TryAdd(data, DataFormats.Html, document, static value => Encoding.UTF8.GetString(RichHtmlCodec.Write(value)));
        TryAdd(data, DataFormats.Rtf, document, static value => Encoding.UTF8.GetString(RichRtfCodec.Write(value)));
        TryAdd(data, DataFormats.XamlPackage, document, static value => RichXamlPackageCodec.Write(value));
        TryAdd(data, DataFormats.Xaml, document, static value => RichXamlCodec.Write(value));
    }

    /// <summary>Writes a format and adds it to a data object.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format name.</param>
    /// <param name="document">The flow view of the selection.</param>
    /// <param name="write">Writes the format.</param>
    private static void TryAdd(DataObject data, string format, FlowDocument document, Func<FlowDocument, object> write)
    {
        try
        {
            data.SetData(format, write(document), false);
        }
        catch (Exception exception) when (exception is NotSupportedException or FormatException)
        {
            // The rendering host cannot encode an image of the selection for this format.
        }
    }
}
