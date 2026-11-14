// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Hands a fixed document sequence, a fixed document, a fixed page, a document paginator or a visual to a page sink, page by page, for
/// a serialization manager. It asks for the same print tickets and reports the same progress as the writer of XPS parts, so a print
/// job looks the same to its caller whether the printer takes XPS or not. The print tickets only decide the size of a page that has none.
/// </summary>
/// <param name="manager">The manager whose events supply print tickets and report progress.</param>
/// <param name="sink">The sink the pages go to.</param>
/// <param name="isBatchMode">Whether every saved visual becomes a page of one document.</param>
internal sealed class PrintPageSerializer(XpsSerializationManager manager, IPrintPageSink sink, bool isBatchMode) : IXpsSerializationEngine
{
    /// <summary>Stores the kind of the first object saved, which decides the documents that wrap the saved objects.</summary>
    private XpsRootKind _root;

    /// <summary>Stores the number of pages handed over for the current document.</summary>
    private int _pageNumber;

    /// <inheritdoc/>
    public bool IsSimulating { get; private set; }

    /// <inheritdoc/>
    public IEnumerator<bool> BeginSave(object serializedObject)
    {
        serializedObject = XpsSerializedObjects.UnwrapFixedPaginator(serializedObject);
        var kind = XpsSerializedObjects.KindOf(serializedObject, isBatchMode);
        if (kind == XpsRootKind.None)
        {
            throw new XpsSerializationException(XpsSerializationMessages.NotSupported);
        }

        if (!IsSimulating)
        {
            _root = kind;
            BeginStructure(serializedObject);
            IsSimulating = true;
        }

        return SaveSteps(serializedObject, kind);
    }

    /// <inheritdoc/>
    public void Commit()
    {
        if (!isBatchMode || !IsSimulating)
        {
            return;
        }

        EndStructure();
        IsSimulating = false;
    }

    /// <summary>Does nothing: a page sink embeds its fonts itself.</summary>
    /// <param name="countPolicy">The number of pages or documents.</param>
    public void SetFontSubsettingCountPolicy(int countPolicy) => _ = countPolicy;

    /// <summary>Does nothing: a page sink embeds its fonts itself.</summary>
    /// <param name="policy">The boundary.</param>
    public void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy) => _ = policy;

    /// <summary>Hands an object over step by step.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> SaveSteps(object serializedObject, XpsRootKind kind)
    {
        using (var steps = ObjectSteps(serializedObject, kind))
        {
            while (steps.MoveNext())
            {
                yield return true;
            }
        }

        if (isBatchMode)
        {
            yield break;
        }

        EndStructure();
        IsSimulating = false;
    }

    /// <summary>Gets the steps that hand an object of a known kind over.</summary>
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

    /// <summary>Starts the sequence and the document that wrap the saved objects.</summary>
    /// <param name="serializedObject">The first object to save.</param>
    private void BeginStructure(object serializedObject)
    {
        if (_root == XpsRootKind.Sequence)
        {
            return;
        }

        _ = manager.RequestPrintTicket(PrintTicketLevel.FixedDocumentSequencePrintTicket);
        if (_root is XpsRootKind.Document or XpsRootKind.Paginator)
        {
            return;
        }

        BeginDocument();
        if (_root != XpsRootKind.Page)
        {
            return;
        }

        _ = XpsSerializedObjects.LayoutPage(manager, (FixedPage)serializedObject);
    }

    /// <summary>Ends the document and the sequence that wrap the saved objects.</summary>
    private void EndStructure()
    {
        if (_root == XpsRootKind.Sequence)
        {
            return;
        }

        if (_root is XpsRootKind.Page or XpsRootKind.Visual)
        {
            EndDocument();
        }

        EndSequence();
    }

    /// <summary>Starts a document.</summary>
    private void BeginDocument()
    {
        _pageNumber = 0;
        _ = manager.RequestPrintTicket(PrintTicketLevel.FixedDocumentPrintTicket);
    }

    /// <summary>Ends a document.</summary>
    /// <exception cref="XpsSerializationException">The document holds no page.</exception>
    private void EndDocument()
    {
        manager.ReportProgress(XpsWritingProgressChangeLevel.FixedDocumentWritingProgress);
        if (_pageNumber > 0)
        {
            return;
        }

        throw new XpsSerializationException(XpsSerializationMessages.NoFixedPages);
    }

    /// <summary>Ends the sequence.</summary>
    /// <exception cref="XpsSerializationException">The sequence holds no document with a page.</exception>
    private void EndSequence()
    {
        if (_pageNumber <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.NoFixedDocuments);
        }

        manager.ReportProgress(XpsWritingProgressChangeLevel.FixedDocumentSequenceWritingProgress);
    }

    /// <summary>Hands a page to the sink and reports it.</summary>
    /// <param name="visual">The content of the page, or null for an empty page.</param>
    /// <param name="size">The size of the page.</param>
    private void AddPage(Visual visual, Size size)
    {
        _pageNumber++;
        sink.AddPage(visual, size);
        manager.ReportProgress(XpsWritingProgressChangeLevel.FixedPageWritingProgress);
    }

    /// <summary>Hands the pages of the documents of a sequence over.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> SequenceSteps(FixedDocumentSequence sequence)
    {
        _ = manager.RequestPrintTicket(PrintTicketLevel.FixedDocumentSequencePrintTicket);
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

    /// <summary>Hands the pages of a document over.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> DocumentSteps(FixedDocument document)
    {
        BeginDocument();
        foreach (var content in document.Pages)
        {
            if (content.GetPageRoot(false) is not { } page)
            {
                continue;
            }

            _ = XpsSerializedObjects.LayoutPage(manager, page);
            AddPage(page, new(page.Width, page.Height));
            yield return true;
        }

        EndDocument();
    }

    /// <summary>Hands a page over that was saved on its own.</summary>
    /// <param name="page">The page, which has been laid out.</param>
    /// <returns>One step.</returns>
    private IEnumerator<bool> PageSteps(FixedPage page)
    {
        AddPage(page, new(page.Width, page.Height));
        yield return true;
    }

    /// <summary>Hands the pages of a paginator over as one document.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The steps, one for each page.</returns>
    private IEnumerator<bool> PaginatorSteps(DocumentPaginator paginator)
    {
        BeginDocument();
        for (var index = 0; !paginator.IsPageCountValid || index < paginator.PageCount; index++)
        {
            var page = paginator.GetPage(index);

            // A paginator that never learns its page count ends at the first page it does not have.
            if (ReferenceEquals(page, DocumentPage.Missing))
            {
                break;
            }

            var printTicket = manager.RequestPrintTicket(PrintTicketLevel.FixedPagePrintTicket);
            AddPage(page.Visual, XpsSerializedObjects.ValidateDocumentSize(page.Size, printTicket));
            yield return true;
        }

        EndDocument();
    }

    /// <summary>Hands a visual over as one page, sized by the visual or by the print ticket.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>One step.</returns>
    private IEnumerator<bool> VisualSteps(Visual visual)
    {
        var printTicket = manager.RequestPrintTicket(PrintTicketLevel.FixedPagePrintTicket);
        AddPage(visual, XpsSerializedObjects.SizeOf(visual, printTicket));
        yield return true;
    }
}
