// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsFixedDocumentSequenceReaderWriter.cs.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Reads and writes the fixed document sequence part of an XPS package.</summary>
internal sealed class XpsFixedDocumentSequenceReaderWriter : XpsPartBase, IXpsFixedDocumentSequenceReader, IXpsFixedDocumentSequenceWriter, INode, IDisposable
{
    /// <summary>The documents the sequence refers to, once they have been read.</summary>
    private readonly List<IXpsFixedDocumentReader> _documents = [];

    /// <summary>Stores the package part of the sequence; null once the sequence is committed.</summary>
    private PackagePart _part;

    /// <summary>Stores the editor of the part data; null once the sequence is committed.</summary>
    private XpsPartEditor _editor;

    /// <summary>Stores the print ticket of the sequence.</summary>
    private PrintTicket _printTicket;

    /// <summary>Stores whether the print ticket has been written.</summary>
    private bool _isPrintTicketCommitted;

    /// <summary>Stores whether the document references have been read.</summary>
    private bool _hasParsedDocuments;

    /// <summary>Stores the number of documents added so far.</summary>
    private int _documentsWritten;

    /// <summary>Stores the thumbnail of the sequence.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsThumbnail _thumbnail;

    /// <summary>Initializes a new instance of the <see cref="XpsFixedDocumentSequenceReaderWriter"/> class.</summary>
    /// <param name="xpsManager">The manager of the package.</param>
    /// <param name="parent">The document the sequence belongs to; not used.</param>
    /// <param name="part">The package part of the sequence.</param>
    internal XpsFixedDocumentSequenceReaderWriter(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager)
    {
        ArgumentNullException.ThrowIfNull(part);
        _ = parent;
        Uri = part.Uri;
        _part = part;
        _editor = new(part);
    }

    /// <inheritdoc cref="IXpsFixedDocumentSequenceReader.PrintTicket"/>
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
    public ReadOnlyCollection<IXpsFixedDocumentReader> FixedDocuments
    {
        get
        {
            UpdateDocumentCache();
            return new(_documents);
        }
    }

    /// <inheritdoc/>
    public XpsThumbnail Thumbnail => _thumbnail ??= CurrentXpsManager.EnsureThumbnail(this, _part);

    /// <summary>Gets the writer of the sequence markup, for a caller that writes the root element itself. The sequence still adds the document references.</summary>
    internal XmlWriter XmlWriter
    {
        get
        {
            _editor.WritesRootElement = false;
            return _editor.XmlWriter;
        }
    }

    /// <inheritdoc/>
    public IXpsFixedDocumentWriter AddFixedDocument()
    {
        var part = CurrentXpsManager.GenerateUniquePart(XpsNames.FixedDocumentContentType);
        var document = new XpsFixedDocumentReaderWriter(CurrentXpsManager, this, part, _documentsWritten + 1);
        _documentsWritten++;
        _editor.PrepareXmlWriter(XpsNames.FixedDocumentSequence, XpsNames.DocumentNamespace);
        var writer = _editor.XmlWriter;
        writer.WriteStartElement(XpsNames.DocumentReference);
        writer.WriteAttributeString(XpsNames.Source, XpsManager.MakeRelativePath(Uri, document.Uri));
        writer.WriteEndElement();
        return document;
    }

    /// <inheritdoc/>
    public XpsThumbnail AddThumbnail(XpsImageType imageType)
    {
        _thumbnail = CurrentXpsManager.AddThumbnail(imageType, this, Thumbnail);
        _ = _part.CreateRelationship(_thumbnail.Uri, TargetMode.Internal, XpsNames.ThumbnailRelationship);
        return _thumbnail;
    }

    /// <inheritdoc/>
    public IXpsFixedDocumentReader GetFixedDocument(Uri documentSource)
    {
        UpdateDocumentCache();
        IXpsFixedDocumentReader found = null;
        foreach (var document in _documents)
        {
            found = documentSource == document.Uri ? document : found;
        }

        return found;
    }

    /// <inheritdoc/>
    public void Commit() => Dispose();

    /// <inheritdoc/>
    public void Dispose()
    {
        CommitPrintTicket();
        _thumbnail = null;
        _editor?.Dispose();
        _editor = null;
        _part = null;
        _documents.Clear();
        _documentsWritten = 0;
        _hasParsedDocuments = false;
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

    /// <summary>Adds the sequence, its documents and everything they depend on to the parts and relationships of a signature.</summary>
    /// <param name="dependents">The parts to sign.</param>
    /// <param name="selectors">The relationships to sign.</param>
    internal void CollectSelfAndDependents(Dictionary<Uri, Uri> dependents, List<PackageRelationshipSelector> selectors)
    {
        dependents[Uri] = Uri;
        UpdateDocumentCache();
        foreach (var document in _documents)
        {
            ((XpsFixedDocumentReaderWriter)document).CollectSelfAndDependents(dependents, selectors);
        }
    }

    /// <summary>Adds the XML parts of the sequence and of its documents to a list.</summary>
    /// <param name="xmlParts">The list of XML parts.</param>
    internal void CollectXmlPartsAndDependents(List<PackagePart> xmlParts)
    {
        xmlParts.Add(_part);
        UpdateDocumentCache();
        foreach (var document in _documents)
        {
            ((XpsFixedDocumentReaderWriter)document).CollectXmlPartsAndDependents(xmlParts);
        }
    }

    /// <summary>Writes the print ticket of the sequence once.</summary>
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

    /// <summary>Reads the document references of the sequence once.</summary>
    private void UpdateDocumentCache()
    {
        if (_hasParsedDocuments)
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
                    if (reader.NodeType == XmlNodeType.Element && reader.Name == XpsNames.DocumentReference && reader.GetAttribute(XpsNames.Source) is { } source)
                    {
                        AddDocumentToCache(PackUriHelper.ResolvePartUri(Uri, new(source, UriKind.Relative)));
                    }
                }
            }
        }

        _hasParsedDocuments = true;
    }

    /// <summary>Wraps a referenced document part.</summary>
    /// <param name="documentUri">The name of the document part.</param>
    private void AddDocumentToCache(Uri documentUri)
    {
        var part = CurrentXpsManager.GetPart(documentUri) ?? throw new XpsPackagingException(XpsMessages.PartNotFound);
        if (!XpsNames.SameContentType(part.ContentType, XpsNames.FixedDocumentContentType))
        {
            throw new XpsPackagingException(XpsMessages.NotAFixedDocument);
        }

        _documents.Add(new XpsFixedDocumentReaderWriter(CurrentXpsManager, null, part, _documents.Count + 1));
    }
}
