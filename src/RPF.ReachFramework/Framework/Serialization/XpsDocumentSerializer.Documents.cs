// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/ReachSerializationUtils.cs.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <content>Writes the document objects: sequences, documents, pages, paginators and visuals.</content>
internal sealed partial class XpsDocumentSerializer
{
    /// <summary>The value of a fully lit color channel.</summary>
    private const byte FullChannel = 255;

    /// <summary>Determines whether the background of a page needs no markup: a white or fully transparent solid color.</summary>
    /// <param name="page">The page.</param>
    /// <returns>Whether the background is left out.</returns>
    private static bool HasPlainBackground(FixedPage page) =>
        page.Background is SolidColorBrush { Color: { A: 0 } or { R: FullChannel, G: FullChannel, B: FullChannel } };

    /// <summary>Gets the steps that write an object of a known kind.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> ObjectSteps(object serializedObject, XpsRootKind kind) => kind switch
    {
        XpsRootKind.Sequence => SequenceSteps((FixedDocumentSequence)serializedObject),
        XpsRootKind.Document => DocumentSteps((FixedDocument)serializedObject),
        XpsRootKind.Page => PageSteps((FixedPage)serializedObject),
        XpsRootKind.Paginator => PaginatorSteps((DocumentPaginator)serializedObject),
        _ => VisualSteps((Visual)serializedObject),
    };

    /// <summary>Writes a sequence with the documents its references hold.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> SequenceSteps(FixedDocumentSequence sequence)
    {
        BeginSequence(sequence.PrintTicket as PrintTicket);
        foreach (var reference in sequence.References)
        {
            if (reference.GetDocument(false) is not { } document)
            {
                continue;
            }

            using var steps = DocumentSteps(document);
            while (steps.MoveNext())
            {
                yield return true;
            }
        }

        EndSequence();
    }

    /// <summary>Writes a document with its pages.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> DocumentSteps(FixedDocument document)
    {
        BeginDocument(document.PrintTicket as PrintTicket);
        foreach (var content in document.Pages)
        {
            if (content.GetPageRoot(false) is not { } page)
            {
                continue;
            }

            _pendingPageTicket = XpsSerializedObjects.LayoutPage(_manager, page);
            WritePage(page);
            yield return true;
        }

        EndDocument();
    }

    /// <summary>Writes a page that was saved on its own.</summary>
    /// <param name="page">The page, which has been laid out.</param>
    /// <returns>One step.</returns>
    private IEnumerator<bool> PageSteps(FixedPage page)
    {
        WritePage(page);
        yield return true;
    }

    /// <summary>Writes a visual as the content of the open page.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>One step.</returns>
    private IEnumerator<bool> VisualSteps(Visual visual)
    {
        _visualWriter.WriteVisual(visual);
        yield return true;
    }

    /// <summary>Writes a fixed page: its size, boxes and name as attributes and its content as paths and canvases.</summary>
    /// <param name="page">The page, which has been laid out.</param>
    private void WritePage(FixedPage page)
    {
        BeginPage(page.Language);
        AddLinkTargets(page);
        PersistTicket(_pendingPageTicket);
        _pendingPageTicket = null;
        PersistTicket(page.PrintTicket as PrintTicket);
        WritePageSize(new(page.Width, page.Height));
        WriteLocalRect(page, FixedPage.ContentBoxProperty, nameof(FixedPage.ContentBox));
        WriteLocalRect(page, FixedPage.BleedBoxProperty, nameof(FixedPage.BleedBox));
        if (!string.IsNullOrEmpty(page.Name))
        {
            _pageWriter.WriteAttributeString(XpsMarkup.Name, page.Name);
        }

        _visualWriter.WritePageContent(page, !HasPlainBackground(page));
        EndPage();
    }

    /// <summary>Writes a rectangle property of a page that was set on the page itself.</summary>
    /// <param name="page">The page.</param>
    /// <param name="property">The property.</param>
    /// <param name="name">The attribute name.</param>
    private void WriteLocalRect(FixedPage page, DependencyProperty property, string name)
    {
        if (page.ReadLocalValue(property) is not Rect rect)
        {
            return;
        }

        _pageWriter.WriteAttributeString(name, XpsMarkupText.Rect(rect));
    }

    /// <summary>Writes the pages of a paginator as one document.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> PaginatorSteps(DocumentPaginator paginator)
    {
        BeginDocument(null);
        _language = (paginator.Source as DependencyObject)?.GetValue(FrameworkContentElement.LanguageProperty) as XmlLanguage;
        for (var index = 0; !paginator.IsPageCountValid || index < paginator.PageCount; index++)
        {
            var page = paginator.GetPage(index);

            // A paginator that never learns its page count ends at the first page it does not have.
            if (ReferenceEquals(page, DocumentPage.Missing))
            {
                break;
            }

            WriteDocumentPage(page);
            yield return true;
        }

        _language = null;
        EndDocument();
    }

    /// <summary>Writes a page of a paginator.</summary>
    /// <param name="page">The page.</param>
    private void WriteDocumentPage(DocumentPage page)
    {
        BeginPage(_language);
        var printTicket = RequestPrintTicket(PrintTicketLevel.FixedPagePrintTicket);
        WritePageSize(XpsSerializedObjects.ValidateDocumentSize(page.Size, printTicket));
        PersistTicket(printTicket);
        if (page.Visual is { } visual)
        {
            AddLinkTargets(visual);
            _visualWriter.WriteVisual(visual);
        }

        EndPage();
    }

    /// <summary>Opens the page that wraps a saved visual, sized by the visual or by the print ticket.</summary>
    /// <param name="visual">The visual.</param>
    private void BeginSimulatedPage(Visual visual)
    {
        BeginPage(null);
        AddLinkTargets(visual);
        var printTicket = RequestPrintTicket(PrintTicketLevel.FixedPagePrintTicket);
        PersistTicket(printTicket);
        WritePageSize(XpsSerializedObjects.SizeOf(visual, printTicket));
    }

    /// <summary>Adds the names of an element and of the elements below it in the logical tree to the link targets of the open page.</summary>
    /// <param name="root">The element.</param>
    private void AddLinkTargets(DependencyObject root)
    {
        var targets = _policy.AcquireStreamForLinkTargets();
        if (targets is null)
        {
            return;
        }

        if (root is FrameworkElement { Name: { Length: > 0 } name } and not FixedPage && !targets.Contains(name))
        {
            targets.Add(name);
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is FrameworkElement element)
            {
                AddLinkTargets(element);
            }
        }
    }
}
