// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Classifies the objects a serialization manager saves and decides the size of their pages.</summary>
internal static class XpsSerializedObjects
{
    /// <summary>The width of a page whose size is not known: 8.5 inches.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The height of a page whose size is not known: 11 inches.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>Replaces the paginator of a fixed document or a fixed document sequence with its source, which is written with its own structure.</summary>
    /// <param name="serializedObject">The object to save.</param>
    /// <returns>The source of a built-in fixed paginator; otherwise the object.</returns>
    internal static object UnwrapFixedPaginator(object serializedObject) => serializedObject switch
    {
        DocumentPaginator { Source: FixedDocument document } paginator when IsNamed(paginator, "FixedDocumentPaginator") => document,
        DocumentPaginator { Source: FixedDocumentSequence sequence } paginator when IsNamed(paginator, "FixedDocumentSequencePaginator") => sequence,
        _ => serializedObject,
    };

    /// <summary>Classifies an object to save.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="isBatchMode">Whether every saved visual becomes a page of one document.</param>
    /// <returns>The kind; <see cref="XpsRootKind.None"/> for an object that cannot be saved in the mode.</returns>
    internal static XpsRootKind KindOf(object serializedObject, bool isBatchMode)
    {
        var type = serializedObject.GetType();
        if (isBatchMode)
        {
            return serializedObject is Visual && type != typeof(FixedPage) ? XpsRootKind.Visual : XpsRootKind.None;
        }

        if (type == typeof(FixedDocumentSequence))
        {
            return XpsRootKind.Sequence;
        }

        if (type == typeof(FixedDocument))
        {
            return XpsRootKind.Document;
        }

        if (type == typeof(FixedPage))
        {
            return XpsRootKind.Page;
        }

        if (serializedObject is Visual)
        {
            return XpsRootKind.Visual;
        }

        return serializedObject is DocumentPaginator ? XpsRootKind.Paginator : XpsRootKind.None;
    }

    /// <summary>Returns a document size, or the media size of a print ticket when the size is not usable.</summary>
    /// <param name="documentSize">The size of the document.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <returns>The size; for an empty or non-finite size the media size of the ticket turned to its orientation, else 8.5 by 11 inches.</returns>
    internal static Size ValidateDocumentSize(Size documentSize, PrintTicket printTicket)
    {
        if (double.IsFinite(documentSize.Width) && double.IsFinite(documentSize.Height) && documentSize.Width != 0 && documentSize.Height != 0)
        {
            return documentSize;
        }

        if (printTicket?.PageMediaSize is not { Width: { } across, Height: { } down })
        {
            return new(DefaultPageWidth, DefaultPageHeight);
        }

        return printTicket.PageOrientation is PageOrientation.Landscape or PageOrientation.ReverseLandscape ? new(down, across) : new(across, down);
    }

    /// <summary>Lays an element out at a document size, unless its layout is valid for that size.</summary>
    /// <param name="element">The element.</param>
    /// <param name="elementSize">The size the element has.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <returns>The size the element is laid out at.</returns>
    internal static Size Layout(UIElement element, Size elementSize, PrintTicket printTicket)
    {
        var size = ValidateDocumentSize(elementSize, printTicket);
        if (element.IsArrangeValid && element.IsMeasureValid && elementSize == size)
        {
            return size;
        }

        element.Measure(size);
        element.Arrange(new(default, size));
        element.UpdateLayout();
        return size;
    }

    /// <summary>Decides the size of the page of a visual: an element is laid out at its own size, anything else gets the size of the print ticket.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="printTicket">The print ticket of the page, or null.</param>
    /// <returns>The size of the page.</returns>
    internal static Size SizeOf(Visual visual, PrintTicket printTicket) =>
        visual is UIElement element ? Layout(element, element.Bounds.Size, printTicket) : ValidateDocumentSize(default, printTicket);

    /// <summary>Asks for the print ticket of a fixed page and lays the page out for it.</summary>
    /// <param name="manager">The manager whose event supplies the print ticket.</param>
    /// <param name="page">The page.</param>
    /// <returns>The print ticket a handler supplied, or null.</returns>
    internal static PrintTicket LayoutPage(XpsSerializationManager manager, FixedPage page)
    {
        var printTicket = manager.RequestPrintTicket(PrintTicketLevel.FixedPagePrintTicket);
        var size = new Size(page.Width, page.Height);
        var laidOut = Layout(page, size, printTicket);
        if (size != laidOut)
        {
            page.Width = laidOut.Width;
            page.Height = laidOut.Height;
        }

        return printTicket;
    }

    /// <summary>Determines whether the type of a paginator has a given name.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="typeName">The type name.</param>
    /// <returns>Whether the names match.</returns>
    private static bool IsNamed(DocumentPaginator paginator, string typeName) => string.Equals(paginator.GetType().Name, typeName, StringComparison.Ordinal);
}
