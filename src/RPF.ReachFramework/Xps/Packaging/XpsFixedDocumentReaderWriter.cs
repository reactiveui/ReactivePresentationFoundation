// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsFixedDocumentReaderWriter.cs.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Text;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Reads and writes a fixed document part of an XPS package.</summary>
internal sealed class XpsFixedDocumentReaderWriter : XpsPartBase, IXpsFixedDocumentReader, IXpsFixedDocumentWriter, INode, IDisposable
{
    /// <summary>The pages the document refers to, once they have been read.</summary>
    private readonly List<IXpsFixedPageReader> _pages = [];

    /// <summary>Stores the package part of the document; null once the document is committed.</summary>
    private PackagePart _part;

    /// <summary>Stores the editor of the part data; null once the document is committed.</summary>
    private XpsPartEditor _editor;

    /// <summary>Stores the print ticket of the document.</summary>
    private PrintTicket _printTicket;

    /// <summary>Stores whether the print ticket has been written.</summary>
    private bool _isPrintTicketCommitted;

    /// <summary>Stores whether the page references have been read.</summary>
    private bool _hasParsedPages;

    /// <summary>Stores the number of pages added so far.</summary>
    private int _pagesWritten;

    /// <summary>Stores the thumbnail of the document.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsThumbnail _thumbnail;

    /// <summary>Stores the page that has been added but not yet committed.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsFixedPageReaderWriter _currentPage;

    /// <summary>Stores the names of the link targets on the page that is being written.</summary>
    private List<string> _linkTargets;

    /// <summary>Stores the signature definitions of the document, once they have been read.</summary>
    private Collection<XpsSignatureDefinition> _signatureDefinitions;

    /// <summary>Stores whether definitions were added or removed since they were last written.</summary>
    private bool _isSignatureCollectionDirty;

    /// <summary>Stores the structure of the document.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsStructure _documentStructure;

    /// <summary>Initializes a new instance of the <see cref="XpsFixedDocumentReaderWriter"/> class.</summary>
    /// <param name="xpsManager">The manager of the package.</param>
    /// <param name="parent">The sequence the document belongs to; not used.</param>
    /// <param name="part">The package part of the document.</param>
    /// <param name="documentNumber">The one-based position of the document in its sequence.</param>
    internal XpsFixedDocumentReaderWriter(XpsManager xpsManager, INode parent, PackagePart part, int documentNumber)
        : base(xpsManager)
    {
        ArgumentNullException.ThrowIfNull(part);
        _ = parent;
        Uri = part.Uri;
        _part = part;
        _editor = new(part);
        DocumentNumber = documentNumber;
    }

    /// <inheritdoc cref="IXpsFixedDocumentReader.PrintTicket"/>
    public PrintTicket PrintTicket
    {
        get => _printTicket ??= CurrentXpsManager.EnsurePrintTicket(Uri);
        set
        {
            if (value is not null && _isPrintTicketCommitted)
            {
                throw new XpsPackagingException(XpsMessages.PrintTicketAlreadyCommitted);
            }

            _printTicket = value?.Clone();
        }
    }

    /// <inheritdoc/>
    public ReadOnlyCollection<IXpsFixedPageReader> FixedPages
    {
        get
        {
            UpdatePageCache();
            return new(_pages);
        }
    }

    /// <inheritdoc/>
    public ICollection<XpsSignatureDefinition> SignatureDefinitions => EnsureSignatureDefinitions();

    /// <inheritdoc cref="IXpsFixedDocumentReader.DocumentNumber"/>
    public int DocumentNumber { get; }

    /// <inheritdoc/>
    public XpsThumbnail Thumbnail => _thumbnail ??= CurrentXpsManager.EnsureThumbnail(this, _part);

    /// <inheritdoc/>
    public XpsStructure DocumentStructure
    {
        get
        {
            EnsureDocumentStructure();
            return _documentStructure;
        }
    }

    /// <summary>Gets the writer of the document markup, for a caller that writes the root element itself. The document still adds the page references.</summary>
    internal XmlWriter XmlWriter
    {
        get
        {
            _editor.WritesRootElement = false;
            return _editor.XmlWriter;
        }
    }

    /// <inheritdoc/>
    public IXpsFixedPageWriter AddFixedPage()
    {
        ObjectDisposedException.ThrowIf(_part is null || CurrentXpsManager.Package is null, typeof(XpsFixedDocumentReaderWriter));
        if (_currentPage is not null)
        {
            throw new XpsPackagingException(XpsMessages.PanelOrSequenceAlreadyOpen);
        }

        _linkTargets = [];
        var part = CurrentXpsManager.GenerateUniquePart(XpsNames.FixedPageContentType);
        _currentPage = new(CurrentXpsManager, this, part, _linkTargets, _pagesWritten + 1);
        _pagesWritten++;
        return _currentPage;
    }

    /// <inheritdoc/>
    public XpsThumbnail AddThumbnail(XpsImageType imageType)
    {
        _thumbnail = CurrentXpsManager.AddThumbnail(imageType, this, Thumbnail);
        _ = _part.CreateRelationship(_thumbnail.Uri, TargetMode.Internal, XpsNames.ThumbnailRelationship);
        return _thumbnail;
    }

    /// <inheritdoc/>
    public XpsStructure AddDocumentStructure()
    {
        if (DocumentStructure is not null)
        {
            throw new XpsPackagingException(XpsMessages.MoreThanOneDocStructure);
        }

        var part = CurrentXpsManager.GeneratePart(XpsNames.DocumentStructureContentType, CurrentXpsManager.CreateStructureUri());
        _documentStructure = new(CurrentXpsManager, this, part);
        AddRelationship(_documentStructure.Uri, XpsNames.StructureRelationship, checkExisting: false);
        return _documentStructure;
    }

    /// <inheritdoc/>
    public IXpsFixedPageReader GetFixedPage(Uri pageSource)
    {
        UpdatePageCache();
        IXpsFixedPageReader found = null;
        foreach (var page in _pages)
        {
            found = page.Uri == pageSource ? page : found;
        }

        return found;
    }

    /// <inheritdoc/>
    public void AddSignatureDefinition(XpsSignatureDefinition signatureDefinition)
    {
        EnsureSignatureDefinitions().Add(signatureDefinition);
        _isSignatureCollectionDirty = true;
    }

    /// <inheritdoc/>
    public void CommitSignatureDefinition()
    {
        var isDirty = _isSignatureCollectionDirty;
        foreach (var definition in EnsureSignatureDefinitions())
        {
            isDirty |= definition.HasBeenModified;
        }

        if (!isDirty)
        {
            return;
        }

        var part = CurrentXpsManager.AddSignatureDefinitionPart(_part);
        using var stream = part.GetStream(FileMode.Create);
        using var writer = new XmlTextWriter(stream, Encoding.UTF8);
        writer.WriteStartDocument();
        writer.WriteStartElement(XpsNames.SignatureDefinitions, XpsNames.SignatureDefinitionsNamespace);
        foreach (var definition in _signatureDefinitions)
        {
            definition.WriteXml(writer);
        }

        writer.WriteEndElement();
        _isSignatureCollectionDirty = false;
    }

    /// <inheritdoc/>
    public void RemoveSignatureDefinition(XpsSignatureDefinition signatureDefinition)
    {
        _ = EnsureSignatureDefinitions().Remove(signatureDefinition);
        _isSignatureCollectionDirty = true;
    }

    /// <inheritdoc/>
    public void Commit() => Dispose();

    /// <inheritdoc/>
    public void Dispose()
    {
        CommitPrintTicket();
        _thumbnail = null;

        // Closing the writer completes the root element and the document.
        _editor?.Dispose();
        _editor = null;
        _part = null;
        _pages.Clear();
        _pagesWritten = 0;
        _hasParsedPages = false;
        base.CommitInternal();
    }

    /// <inheritdoc/>
    void INode.Flush()
    {
        CommitPrintTicket();
        _thumbnail = null;
    }

    /// <inheritdoc/>
    void INode.CommitInternal() => CommitInternal();

    /// <inheritdoc/>
    PackagePart INode.GetPart() => _part;

    /// <inheritdoc/>
    internal override void CommitInternal() => Commit();

    /// <summary>Relates the document part to another part.</summary>
    /// <param name="targetUri">The name of the other part.</param>
    /// <param name="relationshipName">The relationship type.</param>
    /// <param name="checkExisting">Whether an existing relationship to the same target is kept instead of adding another.</param>
    internal void AddRelationship(Uri targetUri, string relationshipName, bool checkExisting = true)
    {
        if (checkExisting && !CurrentXpsManager.Streaming)
        {
            foreach (var relationship in _part.GetRelationships())
            {
                if (relationship.TargetUri.Equals(targetUri))
                {
                    return;
                }
            }
        }

        _ = _part.CreateRelationship(new(XpsManager.MakeRelativePath(Uri, targetUri), UriKind.Relative), TargetMode.Internal, relationshipName);
    }

    /// <summary>Writes the reference to the page that was just committed.</summary>
    internal void CurrentPageCommitted()
    {
        if (_currentPage is not null)
        {
            AddPageToDocument(_currentPage.Uri);
        }

        _currentPage = null;
    }

    /// <summary>Adds the document, its pages and everything they depend on to the parts and relationships of a signature.</summary>
    /// <param name="dependents">The parts to sign.</param>
    /// <param name="selectors">The relationships to sign.</param>
    internal void CollectSelfAndDependents(Dictionary<Uri, Uri> dependents, List<PackageRelationshipSelector> selectors)
    {
        dependents[Uri] = Uri;
        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.SignatureDefinitionsRelationship));
        if (CurrentXpsManager.GetSignatureDefinitionPart(Uri) is { } definitions)
        {
            dependents[definitions.Uri] = definitions.Uri;
        }

        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.RestrictedFontRelationship));
        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.StructureRelationship));
        UpdatePageCache();
        foreach (var page in _pages)
        {
            ((XpsFixedPageReaderWriter)page).CollectSelfAndDependents(dependents, selectors);
        }

        EnsureDocumentStructure();
        if (_documentStructure is null)
        {
            return;
        }

        dependents[_documentStructure.Uri] = _documentStructure.Uri;
    }

    /// <summary>Adds the XML parts of the document and of its pages to a list.</summary>
    /// <param name="xmlParts">The list of XML parts.</param>
    internal void CollectXmlPartsAndDependents(List<PackagePart> xmlParts)
    {
        xmlParts.Add(_part);
        UpdatePageCache();
        foreach (var page in _pages)
        {
            ((XpsFixedPageReaderWriter)page).CollectXmlPartsAndDependents(xmlParts);
        }

        EnsureDocumentStructure();
        if (_documentStructure is not null)
        {
            xmlParts.Add(((INode)_documentStructure).GetPart());
        }

        if (CurrentXpsManager.GetSignatureDefinitionPart(Uri) is not { } definitions)
        {
            return;
        }

        xmlParts.Add(definitions);
    }

    /// <summary>Writes a page reference, with the link targets of the page.</summary>
    /// <param name="pageUri">The name of the page part.</param>
    private void AddPageToDocument(Uri pageUri)
    {
        _editor.PrepareXmlWriter(XpsNames.FixedDocument, XpsNames.DocumentNamespace);
        var writer = _editor.XmlWriter;
        writer.WriteStartElement(XpsNames.PageContent);
        writer.WriteAttributeString(XpsNames.Source, XpsManager.MakeRelativePath(Uri, pageUri));
        if (_linkTargets.Count != 0)
        {
            writer.WriteRaw("<PageContent.LinkTargets>");
            foreach (var name in _linkTargets)
            {
                writer.WriteRaw(string.Create(CultureInfo.InvariantCulture, $"<LinkTarget Name=\"{name}\" />"));
            }

            writer.WriteRaw("</PageContent.LinkTargets>");
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the print ticket of the document once.</summary>
    private void CommitPrintTicket()
    {
        if (_isPrintTicketCommitted)
        {
            return;
        }

        if (_printTicket is not null)
        {
            CurrentXpsManager.WritePrintTicket(this, _part, _printTicket);
        }
        else
        {
            CurrentXpsManager.WriteEmptyPrintTicket(this, _part);
        }

        _isPrintTicketCommitted = true;
    }

    /// <summary>Reads the page references of the document once.</summary>
    private void UpdatePageCache()
    {
        if (_hasParsedPages)
        {
            return;
        }

        using (var stream = _part.GetStream(FileMode.Open))
        {
            if (stream.Length > 0)
            {
                using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.Name == XpsNames.PageContent && reader.GetAttribute(XpsNames.Source) is { } source)
                    {
                        AddPageToCache(PackUriHelper.ResolvePartUri(Uri, new(source, UriKind.Relative)));
                    }
                }
            }
        }

        _hasParsedPages = true;
    }

    /// <summary>Wraps a referenced page part.</summary>
    /// <param name="pageUri">The name of the page part.</param>
    private void AddPageToCache(Uri pageUri)
    {
        var part = CurrentXpsManager.GetPart(pageUri) ?? throw new XpsPackagingException(XpsMessages.PartNotFound);
        if (!XpsNames.SameContentType(part.ContentType, XpsNames.FixedPageContentType))
        {
            throw new XpsPackagingException(XpsMessages.NotAFixedPage);
        }

        _pages.Add(new XpsFixedPageReaderWriter(CurrentXpsManager, this, part, null, _pages.Count + 1));
    }

    /// <summary>Reads the signature definitions of the document once.</summary>
    /// <returns>The signature definitions.</returns>
    private Collection<XpsSignatureDefinition> EnsureSignatureDefinitions()
    {
        if (_signatureDefinitions is not null)
        {
            return _signatureDefinitions;
        }

        _signatureDefinitions = [];
        if (CurrentXpsManager.GetSignatureDefinitionPart(Uri) is not { } part)
        {
            return _signatureDefinitions;
        }

        using var stream = part.GetStream(FileMode.Open);
        using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == XpsNames.SignatureDefinition)
            {
                var definition = new XpsSignatureDefinition();
                definition.ReadXml(reader);
                _signatureDefinitions.Add(definition);
            }
        }

        return _signatureDefinitions;
    }

    /// <summary>Finds the structure part of the document once.</summary>
    private void EnsureDocumentStructure()
    {
        if (_documentStructure is not null)
        {
            return;
        }

        PackageRelationship single = null;
        foreach (var relationship in _part.GetRelationshipsByType(XpsNames.StructureRelationship))
        {
            if (single is not null)
            {
                throw new InvalidDataException(XpsMessages.MoreThanOneDocStructure);
            }

            single = relationship;
        }

        if (single is null)
        {
            return;
        }

        var target = PackUriHelper.ResolvePartUri(single.SourceUri, single.TargetUri);
        if (CurrentXpsManager.GetPart(target) is not { } part)
        {
            return;
        }

        _documentStructure = new(CurrentXpsManager, this, part);
    }
}
