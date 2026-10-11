// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsSerializationManager.cs.
using System.Printing;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Writes a fixed document sequence, a fixed document, a fixed page, a document paginator or a visual as XPS parts through a packaging
/// policy, for a serialization manager. An object below the level of a sequence is wrapped in the sequence, document and page it needs.
/// </summary>
internal sealed partial class XpsDocumentSerializer : IXpsSerializationEngine
{
    /// <summary>The manager whose events supply print tickets and report progress.</summary>
    private readonly XpsSerializationManager _manager;

    /// <summary>The policy the parts are written through.</summary>
    private readonly BasePackagingPolicy _policy;

    /// <summary>Whether every saved visual becomes a page of one document.</summary>
    private readonly bool _isBatchMode;

    /// <summary>Writes the font parts and decides when the font subsets are complete.</summary>
    private readonly XpsFontSubsetter _fonts;

    /// <summary>Writes the image parts.</summary>
    private readonly XpsImageWriter _images;

    /// <summary>Writes the color profile parts.</summary>
    private readonly XpsColorContextWriter _colorContexts;

    /// <summary>Stores the kind of the first object saved, which decides the parts that wrap the saved objects.</summary>
    private XpsRootKind _root;

    /// <summary>Stores whether the wrapping parts are open.</summary>
    private bool _isSimulating;

    /// <summary>Stores the writer of the sequence markup while a sequence is open.</summary>
    private XmlWriter _sequenceWriter;

    /// <summary>Stores the writer of the document markup while a document is open.</summary>
    private XmlWriter _documentWriter;

    /// <summary>Stores the writer of the page markup while a page is open.</summary>
    private XmlWriter _pageWriter;

    /// <summary>Stores the writer of the page content while a page is open.</summary>
    private XpsVisualWriter _visualWriter;

    /// <summary>Stores the number of pages written to the current document.</summary>
    private int _pageNumber;

    /// <summary>Stores whether a document is open.</summary>
    private bool _isDocumentStarted;

    /// <summary>Stores whether a page is open.</summary>
    private bool _isPageStarted;

    /// <summary>Stores the print ticket the event supplied for the page that is written next.</summary>
    private PrintTicket _pendingPageTicket;

    /// <summary>Stores the language of the pages of the paginator that is being written.</summary>
    private XmlLanguage _language;

    /// <summary>Initializes a new instance of the <see cref="XpsDocumentSerializer"/> class.</summary>
    /// <param name="manager">The manager whose events supply print tickets and report progress.</param>
    /// <param name="policy">The policy the parts are written through.</param>
    /// <param name="isBatchMode">Whether every saved visual becomes a page of one document.</param>
    internal XpsDocumentSerializer(XpsSerializationManager manager, BasePackagingPolicy policy, bool isBatchMode)
    {
        _manager = manager;
        _policy = policy;
        _isBatchMode = isBatchMode;
        _images = new(policy);
        _fonts = new(policy);
        _colorContexts = new(policy);
    }

    /// <inheritdoc/>
    public bool IsSimulating => _isSimulating;

    /// <summary>Gets the writer of the font parts.</summary>
    internal XpsFontSubsetter Fonts => _fonts;

    /// <summary>Gets the writer of the image parts.</summary>
    internal XpsImageWriter Images => _images;

    /// <summary>Gets the writer of the color profile parts.</summary>
    internal XpsColorContextWriter ColorContexts => _colorContexts;

    /// <inheritdoc/>
    public IEnumerator<bool> BeginSave(object serializedObject)
    {
        serializedObject = XpsSerializedObjects.UnwrapFixedPaginator(serializedObject);
        var kind = XpsSerializedObjects.KindOf(serializedObject, _isBatchMode);
        if (kind == XpsRootKind.None)
        {
            throw new XpsSerializationException(XpsSerializationMessages.NotSupported);
        }

        if (!_isSimulating)
        {
            _root = kind;
            BeginStructure(serializedObject);
            _isSimulating = true;
        }

        return SaveSteps(serializedObject, kind);
    }

    /// <inheritdoc/>
    public void Commit()
    {
        if (!_isBatchMode || !_isSimulating)
        {
            return;
        }

        EndStructure();
        _isSimulating = false;
    }

    /// <inheritdoc/>
    public void SetFontSubsettingCountPolicy(int countPolicy) => _fonts.SetSubsetCommitCountPolicy(countPolicy);

    /// <inheritdoc/>
    public void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy) => _fonts.SetSubsetCommitPolicy(policy);

    /// <summary>Serializes an object step by step.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The steps.</returns>
    private IEnumerator<bool> SaveSteps(object serializedObject, XpsRootKind kind)
    {
        if (_root == XpsRootKind.Visual)
        {
            BeginSimulatedPage((Visual)serializedObject);
            yield return true;
        }

        using (var steps = ObjectSteps(serializedObject, kind))
        {
            while (steps.MoveNext())
            {
                yield return true;
            }
        }

        if (_root == XpsRootKind.Visual)
        {
            EndPage();
        }

        if (_isBatchMode)
        {
            yield break;
        }

        EndStructure();
        _isSimulating = false;
    }

    /// <summary>Opens the parts that wrap the saved objects.</summary>
    /// <param name="serializedObject">The first object to save.</param>
    private void BeginStructure(object serializedObject)
    {
        if (_root == XpsRootKind.Sequence)
        {
            return;
        }

        BeginSequence(null);
        if (_root is XpsRootKind.Document or XpsRootKind.Paginator)
        {
            return;
        }

        BeginDocument(null);
        if (_root != XpsRootKind.Page)
        {
            return;
        }

        _pendingPageTicket = XpsSerializedObjects.LayoutPage(_manager, (FixedPage)serializedObject);
    }

    /// <summary>Closes the parts that wrap the saved objects.</summary>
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

    /// <summary>Opens the sequence part and starts its markup.</summary>
    /// <param name="ownTicket">The print ticket of the sequence object, or null.</param>
    private void BeginSequence(PrintTicket ownTicket)
    {
        _sequenceWriter = _policy.AcquireXmlWriterForFixedDocumentSequence();
        _sequenceWriter.WriteStartElement(XpsNames.FixedDocumentSequence, XpsNames.DocumentNamespace);
        PersistTicket(RequestPrintTicket(PrintTicketLevel.FixedDocumentSequencePrintTicket));
        PersistTicket(ownTicket);
    }

    /// <summary>Ends the sequence markup and releases the sequence part.</summary>
    /// <exception cref="XpsSerializationException">The sequence holds no document with a page.</exception>
    private void EndSequence()
    {
        _sequenceWriter.WriteEndElement();
        _sequenceWriter = null;
        ReleaseWriter(FontSubsetterCommitPolicies.CommitEntireSequence);
        if (_pageNumber <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.NoFixedDocuments);
        }

        ReportProgress(XpsWritingProgressChangeLevel.FixedDocumentSequenceWritingProgress);
    }

    /// <summary>Opens a document part and starts its markup.</summary>
    /// <param name="ownTicket">The print ticket of the document object, or null.</param>
    /// <exception cref="XpsSerializationException">A document or a page is already open.</exception>
    private void BeginDocument(PrintTicket ownTicket)
    {
        if (_isDocumentStarted)
        {
            throw new XpsSerializationException(XpsSerializationMessages.FixedDocumentInDocument);
        }

        if (_isPageStarted)
        {
            throw new XpsSerializationException(XpsSerializationMessages.FixedDocumentInPage);
        }

        _isDocumentStarted = true;
        _pageNumber = 0;
        _images.BeginDocument();
        _colorContexts.BeginDocument();
        _documentWriter = _policy.AcquireXmlWriterForFixedDocument();
        _documentWriter.WriteStartElement(XpsNames.FixedDocument, XpsNames.DocumentNamespace);
        PersistTicket(RequestPrintTicket(PrintTicketLevel.FixedDocumentPrintTicket));
        PersistTicket(ownTicket);
    }

    /// <summary>Ends the document markup and releases the document part.</summary>
    /// <exception cref="XpsSerializationException">The document holds no page.</exception>
    private void EndDocument()
    {
        _documentWriter.WriteEndElement();
        _documentWriter = null;
        ReleaseWriter(FontSubsetterCommitPolicies.CommitPerDocument);
        ReportProgress(XpsWritingProgressChangeLevel.FixedDocumentWritingProgress);
        if (_pageNumber <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.NoFixedPages);
        }

        _isDocumentStarted = false;
    }

    /// <summary>Opens a page part and starts its markup.</summary>
    /// <param name="language">The language of the page, or null for the default language.</param>
    /// <exception cref="XpsSerializationException">A page is already open.</exception>
    private void BeginPage(XmlLanguage language)
    {
        if (_isPageStarted)
        {
            throw new XpsSerializationException(XpsSerializationMessages.FixedPageInPage);
        }

        _isPageStarted = true;
        _pageNumber++;
        _images.BeginPage();
        _colorContexts.BeginPage();
        _pageWriter = _policy.AcquireXmlWriterForFixedPage();
        _pageWriter.WriteStartElement(XpsMarkup.FixedPage, XpsNames.DocumentNamespace);
        _pageWriter.WriteAttributeString("xmlns", "x", null, XpsMarkup.ResourceDictionaryKeyNamespace);
        _pageWriter.WriteAttributeString("xml", "lang", null, language?.IetfLanguageTag is { Length: > 0 } tag ? tag : XpsMarkup.DefaultLanguage);
        _visualWriter = new(_policy.AcquireXmlWriterForPage(), _images, _fonts, _colorContexts);
    }

    /// <summary>Writes the size of the open page.</summary>
    /// <param name="size">The size.</param>
    private void WritePageSize(Size size)
    {
        _visualWriter.PageSize = size;
        _pageWriter.WriteAttributeString(XpsMarkup.Width, XpsMarkupText.Number(size.Width));
        _pageWriter.WriteAttributeString(XpsMarkup.Height, XpsMarkupText.Number(size.Height));
    }

    /// <summary>Puts the page together, ends its markup and releases the page part.</summary>
    private void EndPage()
    {
        _policy.PreCommitCurrentPage();
        _pageWriter.WriteEndElement();
        _pageWriter = null;
        _visualWriter = null;
        ReleaseWriter(FontSubsetterCommitPolicies.CommitPerPage);
        ReportProgress(XpsWritingProgressChangeLevel.FixedPageWritingProgress);
        _isPageStarted = false;
    }

    /// <summary>Releases the writer of a part and lets the packaging policy write the committed parts when the font subsets are complete.</summary>
    /// <param name="level">The level of the part: a page, a document or the sequence.</param>
    private void ReleaseWriter(FontSubsetterCommitPolicies level)
    {
        var isSubsetComplete = _fonts.CommitFontSubsetsSignal(level);
        if (level == FontSubsetterCommitPolicies.CommitPerPage)
        {
            _policy.ReleaseXmlWriterForFixedPage();
        }
        else if (level == FontSubsetterCommitPolicies.CommitPerDocument)
        {
            _policy.ReleaseXmlWriterForFixedDocument();
        }
        else
        {
            _policy.ReleaseXmlWriterForFixedDocumentSequence();
        }

        if (!isSubsetComplete)
        {
            return;
        }

        (_policy as XpsPackagingPolicy)?.InterleavingPolicy.SignalSubsetComplete();
    }

    /// <summary>Asks the print ticket event of the manager for the print ticket of a part.</summary>
    /// <param name="level">The level of the part.</param>
    /// <returns>The print ticket a handler supplied, or null.</returns>
    private PrintTicket RequestPrintTicket(PrintTicketLevel level) => _manager.RequestPrintTicket(level);

    /// <summary>Sets a print ticket on the innermost open part.</summary>
    /// <param name="printTicket">The print ticket, or null to set none.</param>
    private void PersistTicket(PrintTicket printTicket)
    {
        if (printTicket is null)
        {
            return;
        }

        _policy.PersistPrintTicket(printTicket);
    }

    /// <summary>Raises the progress event of the manager.</summary>
    /// <param name="level">The level of the part that was written.</param>
    private void ReportProgress(XpsWritingProgressChangeLevel level) => _manager.ReportProgress(level);
}
