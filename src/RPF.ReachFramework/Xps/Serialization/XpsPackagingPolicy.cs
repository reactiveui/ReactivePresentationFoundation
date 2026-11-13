// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsPackagingPolicy.cs.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Runtime.InteropServices;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Writes the parts of a serialized document into an <see cref="XpsDocument"/>. A serializer acquires the writer or stream of a part,
/// writes to it and releases it; the part is committed when its last user has released it.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares this event with its own delegate type.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares this event with its own delegate type.")]
public class XpsPackagingPolicy : BasePackagingPolicy
{
    /// <summary>The package the parts are written to.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the document and closes it; as in WPF the policy only writes into it.")]
    private readonly XpsDocument _document;

    /// <summary>The order in which committed parts are written.</summary>
    private readonly XpsInterleavingPolicy _interleaving;

    /// <summary>The fonts acquired by name, with the number of times each was acquired.</summary>
    private readonly Dictionary<string, XpsResourceSlot<XpsFont>> _fonts = [with(StringComparer.Ordinal)];

    /// <summary>The font acquired without a name.</summary>
    private readonly XpsResourceSlot<XpsFont> _font = new();

    /// <summary>The image that is being written.</summary>
    private readonly XpsResourceSlot<XpsImage> _image = new();

    /// <summary>The color profile that is being written.</summary>
    private readonly XpsResourceSlot<XpsColorContext> _colorContext = new();

    /// <summary>The resource dictionary part that is being written.</summary>
    private readonly XpsResourceSlot<XpsResourceDictionary> _resourceDictionary = new();

    /// <summary>Stores the sequence that is being written.</summary>
    private XpsFixedDocumentSequenceReaderWriter _sequenceWriter;

    /// <summary>Stores the document that is being written.</summary>
    private XpsFixedDocumentReaderWriter _documentWriter;

    /// <summary>Stores the page that is being written.</summary>
    private XpsFixedPageReaderWriter _pageWriter;

    /// <summary>Stores how often the sequence writer was acquired and not yet released.</summary>
    private int _sequenceReferences;

    /// <summary>Stores how often the document writer was acquired and not yet released.</summary>
    private int _documentReferences;

    /// <summary>Stores how often the page writer was acquired and not yet released.</summary>
    private int _pageReferences;

    /// <summary>Stores how fonts are being acquired: without a name, or by name.</summary>
    private FontAcquireMode _fontAcquireMode;

    /// <summary>Stores the subscribers of the packaging progress event.</summary>
    private PackagingProgressEventHandler _packagingProgressEvent;

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingPolicy"/> class that commits every part as soon as it is released.</summary>
    /// <param name="xpsPackage">The package the parts are written to.</param>
    public XpsPackagingPolicy(XpsDocument xpsPackage)
        : this(xpsPackage, PackageInterleavingOrder.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingPolicy"/> class.</summary>
    /// <param name="xpsPackage">The package the parts are written to.</param>
    /// <param name="interleavingType">The order in which the parts are written.</param>
    public XpsPackagingPolicy(XpsDocument xpsPackage, PackageInterleavingOrder interleavingType)
    {
        ArgumentNullException.ThrowIfNull(xpsPackage);
        _document = xpsPackage;
        _interleaving = new(interleavingType, true, ReportProgress);
        _interleaving.AddItem(xpsPackage);
    }

    /// <summary>Occurs when a part is added to the package or a set of parts is committed.</summary>
    public event PackagingProgressEventHandler PackagingProgressEvent
    {
        add => _packagingProgressEvent += value;
        remove => _packagingProgressEvent -= value;
    }

    /// <summary>The ways the fonts of a page can be acquired, which cannot be mixed.</summary>
    private enum FontAcquireMode
    {
        /// <summary>No font is open.</summary>
        None,

        /// <summary>One font is open, acquired without a name.</summary>
        Single,

        /// <summary>Fonts are open that were acquired by name.</summary>
        Multiple,
    }

    /// <summary>Gets the part name of the document that is being written, or null.</summary>
    public override Uri CurrentFixedDocumentUri => _documentWriter?.Uri;

    /// <summary>Gets the part name of the page that is being written, or null.</summary>
    public override Uri CurrentFixedPageUri => _pageWriter?.Uri;

    /// <summary>Gets the order in which committed parts are written.</summary>
    internal XpsInterleavingPolicy InterleavingPolicy => _interleaving;

    /// <summary>Acquires the stream of a color profile of the current page, adding the profile on the first call.</summary>
    /// <param name="resourceId">The identifier of the profile; it is not used.</param>
    /// <returns>The stream and part name of the profile.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override XpsResourceStream AcquireResourceStreamForXpsColorContext(string resourceId) =>
        _colorContext.Acquire(this, static policy => policy.Track(policy.RequirePage().AddColorContext()));

    /// <summary>Acquires the stream of the one font of the current page, adding the font on the first call.</summary>
    /// <returns>The stream and part name of the font, or null while fonts are acquired by name.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override XpsResourceStream AcquireResourceStreamForXpsFont()
    {
        if (_fontAcquireMode == FontAcquireMode.Multiple)
        {
            return null;
        }

        _fontAcquireMode = FontAcquireMode.Single;
        return _font.Acquire(this, static policy => policy.Track(policy.RequirePage().AddFont()));
    }

    /// <summary>Acquires the stream of a named font of the current page, adding the font on the first call for the name.</summary>
    /// <param name="resourceId">The name that identifies the font.</param>
    /// <returns>The stream and part name of the font, or null while a font is acquired without a name.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override XpsResourceStream AcquireResourceStreamForXpsFont(string resourceId)
    {
        if (_fontAcquireMode == FontAcquireMode.Single)
        {
            return null;
        }

        _fontAcquireMode = FontAcquireMode.Multiple;
        ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_fonts, resourceId, out _);
        slot ??= new();
        return slot.Acquire(this, static policy => policy.Track(policy.RequirePage().AddFont()));
    }

    /// <summary>Acquires the stream of an image of the current page, adding the image on the first call.</summary>
    /// <param name="resourceId">The content type of the image.</param>
    /// <returns>The stream and part name of the image.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override XpsResourceStream AcquireResourceStreamForXpsImage(string resourceId) =>
        _image.Acquire((Policy: this, ContentType: resourceId), static state => state.Policy.Track(state.Policy.RequirePage().AddImage(state.ContentType)));

    /// <summary>Acquires the stream of a resource dictionary part of the current page, adding the part on the first call.</summary>
    /// <param name="resourceId">The identifier of the dictionary; it is not used.</param>
    /// <returns>The stream and part name of the dictionary.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override XpsResourceStream AcquireResourceStreamForXpsResourceDictionary(string resourceId) =>
        _resourceDictionary.Acquire(this, static policy => policy.Track(policy.RequirePage().AddResourceDictionary()));

    /// <summary>Gets the list that collects the names of the link targets on the current page.</summary>
    /// <returns>The list of names.</returns>
    /// <exception cref="ArgumentNullException">No page is being written.</exception>
    [SuppressMessage("Usage", "SST1463", Justification = "WPF reports the missing page writer with this name.")]
    public override IList<string> AcquireStreamForLinkTargets() =>
        _pageWriter is { } page ? page.LinkTargetStream : throw new ArgumentNullException("CurrentFixedPageWriter");

    /// <summary>Acquires the writer of the document markup, adding a document to the sequence on the first call.</summary>
    /// <returns>The writer, or null when no sequence is being written.</returns>
    public override XmlWriter AcquireXmlWriterForFixedDocument()
    {
        if (_documentReferences == 0 && _sequenceWriter is { } sequence)
        {
            _documentWriter = (XpsFixedDocumentReaderWriter)sequence.AddFixedDocument();
            _interleaving.AddItem(_documentWriter);
        }

        _documentReferences++;
        return _documentWriter?.XmlWriter;
    }

    /// <summary>Acquires the writer of the sequence markup, adding the sequence to the package on the first call.</summary>
    /// <returns>The writer.</returns>
    public override XmlWriter AcquireXmlWriterForFixedDocumentSequence()
    {
        if (_sequenceReferences == 0)
        {
            _sequenceWriter = (XpsFixedDocumentSequenceReaderWriter)_document.AddFixedDocumentSequence();
            _interleaving.AddItem(_sequenceWriter);
        }

        _sequenceReferences++;
        return _sequenceWriter.XmlWriter;
    }

    /// <summary>Acquires the writer of the page markup, adding a page to the document on the first call.</summary>
    /// <returns>The writer, or null when no document is being written.</returns>
    public override XmlWriter AcquireXmlWriterForFixedPage()
    {
        if (_pageReferences == 0 && _documentWriter is { } document)
        {
            _pageWriter = (XpsFixedPageReaderWriter)document.AddFixedPage();
            _interleaving.AddItem(_pageWriter);
        }

        _pageReferences++;
        return _pageWriter?.XmlWriter;
    }

    /// <summary>Gets the writer that collects the content of the current page until <see cref="PreCommitCurrentPage"/> is called.</summary>
    /// <returns>The writer.</returns>
    /// <exception cref="InvalidOperationException">No page is being written.</exception>
    public override XmlWriter AcquireXmlWriterForPage() => RequirePageWriter().PageXmlWriter;

    /// <summary>Gets the writer that collects the resource dictionary entries of the current page until <see cref="PreCommitCurrentPage"/> is called.</summary>
    /// <returns>The writer.</returns>
    /// <exception cref="InvalidOperationException">No page is being written.</exception>
    public override XmlWriter AcquireXmlWriterForResourceDictionary() => RequirePageWriter().ResourceDictionaryXmlWriter;

    /// <summary>Sets the print ticket of the innermost part that is being written: the page, else the document, else the sequence.</summary>
    /// <param name="printTicket">The print ticket.</param>
    public override void PersistPrintTicket(PrintTicket printTicket)
    {
        ArgumentNullException.ThrowIfNull(printTicket);
        if (_pageWriter is { } page)
        {
            page.PrintTicket = printTicket;
            return;
        }

        if (_documentWriter is { } document)
        {
            document.PrintTicket = printTicket;
            return;
        }

        _sequenceWriter?.PrintTicket = printTicket;
    }

    /// <summary>Writes the collected resources and content of the current page into its markup.</summary>
    /// <exception cref="InvalidOperationException">No page is being written.</exception>
    public override void PreCommitCurrentPage() => RequirePageWriter().PrepareCommit();

    /// <summary>Relates the current page to a part it uses. Nothing happens when no page is being written.</summary>
    /// <param name="targetUri">The name of the part.</param>
    /// <param name="relationshipName">The relationship type.</param>
    public override void RelateResourceToCurrentPage(Uri targetUri, string relationshipName) => _pageWriter?.AddRelationship(targetUri, relationshipName);

    /// <summary>Marks a font as restricted for the current document. Nothing happens when no document is being written.</summary>
    /// <param name="targetUri">The name of the font part.</param>
    public override void RelateRestrictedFontToCurrentDocument(Uri targetUri) => _documentWriter?.AddRelationship(targetUri, XpsNames.RestrictedFontRelationship);

    /// <summary>Releases the stream of the color profile and commits the profile after the last release.</summary>
    /// <exception cref="XpsSerializationException">No color profile is open.</exception>
    public override void ReleaseResourceStreamForXpsColorContext() => CommitReleased(_colorContext.Release());

    /// <summary>Releases the stream of the font acquired without a name and commits the font after the last release.</summary>
    /// <exception cref="XpsSerializationException">No font is open.</exception>
    public override void ReleaseResourceStreamForXpsFont()
    {
        if (_fontAcquireMode != FontAcquireMode.Single || _font.Release() is not { } font)
        {
            return;
        }

        _interleaving.Commit(font);
        _fontAcquireMode = FontAcquireMode.None;
    }

    /// <summary>Releases the stream of a named font and commits the font after the last release.</summary>
    /// <param name="resourceId">The name that identifies the font.</param>
    /// <exception cref="XpsSerializationException">No font with the name is open.</exception>
    public override void ReleaseResourceStreamForXpsFont(string resourceId)
    {
        if (_fontAcquireMode != FontAcquireMode.Multiple)
        {
            return;
        }

        if (!_fonts.TryGetValue(resourceId, out var slot))
        {
            throw new XpsSerializationException(XpsSerializationMessages.CannotReleaseXmlWriter);
        }

        if (slot.Release() is not { } font)
        {
            return;
        }

        _interleaving.Commit(font);
        _ = _fonts.Remove(resourceId);
        if (_fonts.Count != 0)
        {
            return;
        }

        _fontAcquireMode = FontAcquireMode.None;
    }

    /// <summary>Releases the stream of the image and commits the image after the last release.</summary>
    /// <exception cref="XpsSerializationException">No image is open.</exception>
    public override void ReleaseResourceStreamForXpsImage() => CommitReleased(_image.Release());

    /// <summary>Releases the stream of the resource dictionary part and commits the part after the last release.</summary>
    /// <exception cref="XpsSerializationException">No resource dictionary part is open.</exception>
    public override void ReleaseResourceStreamForXpsResourceDictionary() => CommitReleased(_resourceDictionary.Release());

    /// <summary>Releases the writer of the document markup and commits the document after the last release.</summary>
    /// <exception cref="XpsSerializationException">No document is being written.</exception>
    public override void ReleaseXmlWriterForFixedDocument()
    {
        if (_documentWriter is not { } document || _documentReferences <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.CannotReleaseXmlWriter);
        }

        _documentReferences--;
        if (_documentReferences != 0)
        {
            return;
        }

        _interleaving.Commit(document);
        _documentWriter = null;
        _pageWriter = null;
        _pageReferences = 0;
    }

    /// <summary>Releases the writer of the sequence markup and commits the sequence after the last release.</summary>
    /// <exception cref="XpsSerializationException">No sequence is being written.</exception>
    public override void ReleaseXmlWriterForFixedDocumentSequence()
    {
        if (_sequenceWriter is not { } sequence || _sequenceReferences <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.CannotReleaseXmlWriter);
        }

        _sequenceReferences--;
        if (_sequenceReferences != 0)
        {
            return;
        }

        _interleaving.Commit(sequence);
        _sequenceWriter = null;
        _documentWriter = null;
        _pageWriter = null;
        _documentReferences = 0;
        _pageReferences = 0;
    }

    /// <summary>Releases the writer of the page markup and commits the page after the last release.</summary>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    public override void ReleaseXmlWriterForFixedPage()
    {
        if (_pageWriter is not { } page || _pageReferences <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.CannotReleaseXmlWriter);
        }

        _pageReferences--;
        if (_pageReferences != 0)
        {
            return;
        }

        _interleaving.Commit(page);
        _pageWriter = null;

        // The document may add its next page even when the write order holds this one back.
        _documentWriter.CurrentPageCommitted();
    }

    /// <summary>Gets the page that is being written, for a resource of it.</summary>
    /// <returns>The page.</returns>
    /// <exception cref="XpsSerializationException">No page is being written.</exception>
    private XpsFixedPageReaderWriter RequirePage() => _pageWriter ?? throw new XpsSerializationException(XpsSerializationMessages.NoFixedPageWriter);

    /// <summary>Gets the page that is being written, for one of its writers.</summary>
    /// <returns>The page.</returns>
    /// <exception cref="InvalidOperationException">No page is being written.</exception>
    private XpsFixedPageReaderWriter RequirePageWriter() =>
        _pageWriter ?? throw new InvalidOperationException(XpsSerializationMessages.CurrentFixedPageWriterUninitialized);

    /// <summary>Raises the packaging progress event. As in WPF the sender is the internal write order object.</summary>
    /// <param name="e">The progress.</param>
    private void ReportProgress(PackagingProgressEventArgs e) => _packagingProgressEvent?.Invoke(_interleaving, e);

    /// <summary>Adds a new resource to the open parts.</summary>
    /// <typeparam name="TResource">The kind of resource.</typeparam>
    /// <param name="resource">The resource, or null when it could not be added.</param>
    /// <returns>The resource.</returns>
    private TResource Track<TResource>(TResource resource)
        where TResource : XpsResource
    {
        if (resource is not null)
        {
            _interleaving.AddItem(resource);
        }

        return resource;
    }

    /// <summary>Commits a resource whose stream was released for the last time.</summary>
    /// <param name="resource">The resource, or null when its stream is still in use.</param>
    private void CommitReleased(XpsResource resource)
    {
        if (resource is null)
        {
            return;
        }

        _interleaving.Commit(resource);
    }
}
