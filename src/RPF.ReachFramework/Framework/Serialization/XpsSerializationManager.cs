// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsSerializationManager.cs.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Serializes a fixed document sequence, a fixed document, a fixed page, a document paginator or a visual as XPS parts, which it writes
/// through a packaging policy. An object below the level of a sequence is wrapped in the sequence, document and page it needs.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
public partial class XpsSerializationManager : PackageSerializationManager
{
    /// <summary>The policy the parts are written through.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the packaging policy; as in WPF the manager only writes through it.")]
    private readonly BasePackagingPolicy _policy;

    /// <summary>Writes the font parts and decides when the font subsets are complete.</summary>
    private readonly XpsFontSubsetter _fonts;

    /// <summary>Writes the image parts.</summary>
    private readonly XpsImageWriter _images;

    /// <summary>Writes the color profile parts.</summary>
    private readonly XpsColorContextWriter _colorContexts;

    /// <summary>Stores the subscribers of the print ticket event.</summary>
    private XpsSerializationPrintTicketRequiredEventHandler _xpsSerializationPrintTicketRequired;

    /// <summary>Stores the subscribers of the progress event.</summary>
    private XpsSerializationProgressChangedEventHandler _xpsSerializationProgressChanged;

    /// <summary>Stores the kind of the first object saved, which decides the parts that wrap the saved objects.</summary>
    private RootKind _root;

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

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManager"/> class.</summary>
    /// <param name="packagingPolicy">The policy the parts are written through.</param>
    /// <param name="batchMode">True to write every saved visual as a page of one document, which <see cref="Commit"/> completes.</param>
    public XpsSerializationManager(BasePackagingPolicy packagingPolicy, bool batchMode)
    {
        ArgumentNullException.ThrowIfNull(packagingPolicy);
        _policy = packagingPolicy;
        _images = new(packagingPolicy);
        _fonts = new(packagingPolicy);
        _colorContexts = new(packagingPolicy);
        IsBatchMode = batchMode;
    }

    /// <summary>Occurs before a sequence, a document or a page is written, so a handler can supply its print ticket.</summary>
    public event XpsSerializationPrintTicketRequiredEventHandler XpsSerializationPrintTicketRequired
    {
        add => _xpsSerializationPrintTicketRequired += value;
        remove => _xpsSerializationPrintTicketRequired -= value;
    }

    /// <summary>Occurs when a page, a document or the sequence has been written.</summary>
    public event XpsSerializationProgressChangedEventHandler XpsSerializationProgressChanged
    {
        add => _xpsSerializationProgressChanged += value;
        remove => _xpsSerializationProgressChanged -= value;
    }

    /// <summary>The kinds of object that can be saved.</summary>
    private enum RootKind
    {
        /// <summary>An object that cannot be saved.</summary>
        None,

        /// <summary>A fixed document sequence.</summary>
        Sequence,

        /// <summary>A fixed document.</summary>
        Document,

        /// <summary>A fixed page.</summary>
        Page,

        /// <summary>A document paginator.</summary>
        Paginator,

        /// <summary>A visual, which becomes the content of one page.</summary>
        Visual,
    }

    /// <summary>Gets a value indicating whether every saved visual becomes a page of one document.</summary>
    public bool IsBatchMode { get; }

    /// <summary>Gets the policy the parts are written through.</summary>
    internal BasePackagingPolicy PackagingPolicy => _policy;

    /// <summary>Gets the writer of the font parts.</summary>
    internal XpsFontSubsetter Fonts => _fonts;

    /// <summary>Gets the writer of the image parts.</summary>
    internal XpsImageWriter Images => _images;

    /// <summary>Gets the writer of the color profile parts.</summary>
    internal XpsColorContextWriter ColorContexts => _colorContexts;

    /// <summary>Gets a value indicating whether the parts that wrap the saved objects are open.</summary>
    private protected bool IsSimulating => _isSimulating;

    /// <summary>Completes the document and the sequence of a batch. Nothing happens outside batch mode or before the first visual is saved.</summary>
    public virtual void Commit()
    {
        if (!IsBatchMode || !_isSimulating)
        {
            return;
        }

        EndStructure();
        _isSimulating = false;
    }

    /// <summary>Serializes an object.</summary>
    /// <param name="serializedObject">
    /// A <see cref="FixedDocumentSequence"/>, <see cref="FixedDocument"/>, <see cref="FixedPage"/>, <see cref="DocumentPaginator"/> or
    /// <see cref="Visual"/>; in batch mode a visual other than a fixed page.
    /// </param>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    public override void SaveAsXaml(object serializedObject)
    {
        using var steps = BeginSave(serializedObject);
        while (steps.MoveNext())
        {
            // Each step writes one page.
        }
    }

    /// <summary>Sets the number of pages or documents after which the font subsets are committed.</summary>
    /// <param name="countPolicy">The number of pages or documents.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count is less than one, or not one while fonts are committed for the whole sequence.</exception>
    public void SetFontSubsettingCountPolicy(int countPolicy) => _fonts.SetSubsetCommitCountPolicy(countPolicy);

    /// <summary>Sets the part boundary at which the font subsets are committed.</summary>
    /// <param name="policy">The boundary: every page, every document or the whole sequence.</param>
    /// <exception cref="ArgumentOutOfRangeException">The whole sequence is chosen while the count is not one.</exception>
    public void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy) => _fonts.SetSubsetCommitPolicy(policy);

    /// <summary>Gets the serialization manager a type converter context provides.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The manager.</returns>
    /// <exception cref="XpsSerializationException">The context provides no serialization manager.</exception>
    internal static XpsSerializationManager From(IServiceProvider context) =>
        context.GetService(typeof(XpsSerializationManager)) as XpsSerializationManager
        ?? throw new XpsSerializationException(XpsSerializationMessages.MustHaveSerializationManager);

    /// <summary>Checks an object, opens the parts that wrap it and returns the steps that serialize it.</summary>
    /// <param name="serializedObject">The object to serialize.</param>
    /// <returns>The steps. Each step writes one page; the last one closes the parts that are complete.</returns>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    private protected IEnumerator<bool> BeginSave(object serializedObject)
    {
        ArgumentNullException.ThrowIfNull(serializedObject);
        serializedObject = UnwrapFixedPaginator(serializedObject);
        var kind = KindOf(serializedObject);
        if (kind == RootKind.None)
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

    /// <summary>Replaces the paginator of a fixed document or a fixed document sequence with its source, which is written with its own structure.</summary>
    /// <param name="serializedObject">The object to save.</param>
    /// <returns>The source of a built-in fixed paginator; otherwise the object.</returns>
    private static object UnwrapFixedPaginator(object serializedObject) => serializedObject switch
    {
        DocumentPaginator { Source: FixedDocument document } paginator when IsNamed(paginator, "FixedDocumentPaginator") => document,
        DocumentPaginator { Source: FixedDocumentSequence sequence } paginator when IsNamed(paginator, "FixedDocumentSequencePaginator") => sequence,
        _ => serializedObject,
    };

    /// <summary>Determines whether the type of a paginator has a given name.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="typeName">The type name.</param>
    /// <returns>Whether the names match.</returns>
    private static bool IsNamed(DocumentPaginator paginator, string typeName) => string.Equals(paginator.GetType().Name, typeName, StringComparison.Ordinal);

    /// <summary>Classifies an object to save.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <returns>The kind; <see cref="RootKind.None"/> for an object that cannot be saved in the current mode.</returns>
    private RootKind KindOf(object serializedObject)
    {
        var type = serializedObject.GetType();
        if (IsBatchMode)
        {
            return serializedObject is Visual && type != typeof(FixedPage) ? RootKind.Visual : RootKind.None;
        }

        if (type == typeof(FixedDocumentSequence))
        {
            return RootKind.Sequence;
        }

        if (type == typeof(FixedDocument))
        {
            return RootKind.Document;
        }

        if (type == typeof(FixedPage))
        {
            return RootKind.Page;
        }

        if (serializedObject is Visual)
        {
            return RootKind.Visual;
        }

        return serializedObject is DocumentPaginator ? RootKind.Paginator : RootKind.None;
    }

    /// <summary>Serializes an object step by step.</summary>
    /// <param name="serializedObject">The object.</param>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The steps.</returns>
    private IEnumerator<bool> SaveSteps(object serializedObject, RootKind kind)
    {
        if (_root == RootKind.Visual)
        {
            BeginSimulatedPage((Visual)serializedObject);
        }

        using (var steps = ObjectSteps(serializedObject, kind))
        {
            while (steps.MoveNext())
            {
                yield return true;
            }
        }

        if (_root == RootKind.Visual)
        {
            EndPage();
        }

        if (IsBatchMode)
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
        if (_root == RootKind.Sequence)
        {
            return;
        }

        BeginSequence(null);
        if (_root is RootKind.Document or RootKind.Paginator)
        {
            return;
        }

        BeginDocument(null);
        if (_root != RootKind.Page)
        {
            return;
        }

        _pendingPageTicket = LayoutPage((FixedPage)serializedObject);
    }

    /// <summary>Closes the parts that wrap the saved objects.</summary>
    private void EndStructure()
    {
        if (_root == RootKind.Sequence)
        {
            return;
        }

        if (_root is RootKind.Page or RootKind.Visual)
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

    /// <summary>Asks the print ticket event for the print ticket of a part.</summary>
    /// <param name="level">The level of the part.</param>
    /// <returns>The print ticket a handler supplied, or null.</returns>
    private PrintTicket RequestPrintTicket(PrintTicketLevel level)
    {
        if (_xpsSerializationPrintTicketRequired is not { } handler)
        {
            return null;
        }

        var e = new XpsSerializationPrintTicketRequiredEventArgs(level, 0);
        handler(this, e);
        return e.PrintTicket;
    }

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

    /// <summary>Raises the progress event.</summary>
    /// <param name="level">The level of the part that was written.</param>
    private void ReportProgress(XpsWritingProgressChangeLevel level) => _xpsSerializationProgressChanged?.Invoke(this, new(level, 0, 0, null));
}
