// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsDocument.cs.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents an XPS document package: a fixed document sequence with its documents, pages and resources.</summary>
/// <remarks>The package format is the Open Packaging Conventions over a ZIP archive, so documents are read and written on every platform.</remarks>
[SuppressMessage("Style", "SST1419", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Style", "RCS1043", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public partial class XpsDocument : XpsPartBase, INode, IDisposable
{
    /// <summary>Stores the thumbnail of the package.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsThumbnail _thumbnail;

    /// <summary>Stores whether the document has been closed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class over a package, compressing new parts as much as possible.</summary>
    /// <param name="package">The package. The caller keeps ownership and closes it.</param>
    public XpsDocument(Package package)
        : this(package, CompressionOption.Maximum)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class over a package.</summary>
    /// <param name="package">The package. The caller keeps ownership and closes it.</param>
    /// <param name="compressionOption">The compression applied to new parts other than images.</param>
    public XpsDocument(Package package, CompressionOption compressionOption)
        : this(package, compressionOption, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class over a package with a known location.</summary>
    /// <param name="package">The package. The caller keeps ownership and closes it.</param>
    /// <param name="compressionOption">The compression applied to new parts other than images.</param>
    /// <param name="path">The location of the package, which becomes the URI of the document; may be null.</param>
    public XpsDocument(Package package, CompressionOption compressionOption, string path)
        : base(new(package, compressionOption))
    {
        if (path is null)
        {
            return;
        }

        Uri = new(path, UriKind.RelativeOrAbsolute);
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class over a package file, compressing new parts as much as possible.</summary>
    /// <param name="path">The path of the package file.</param>
    /// <param name="packageAccess">The access the package is opened with.</param>
    public XpsDocument(string path, FileAccess packageAccess)
        : this(path, packageAccess, CompressionOption.Maximum)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class over a package file, which the document opens and closes.</summary>
    /// <param name="path">The path of the package file.</param>
    /// <param name="packageAccess">The access the package is opened with.</param>
    /// <param name="compressionOption">The compression applied to new parts other than images.</param>
    public XpsDocument(string path, FileAccess packageAccess, CompressionOption compressionOption)
        : base(new(path, packageAccess, compressionOption))
    {
        var uri = new Uri(path, UriKind.RelativeOrAbsolute);
        Uri = uri.IsAbsoluteUri ? uri : new(new Uri($"{Directory.GetCurrentDirectory()}/"), uri);
    }

    /// <summary>Gets the core properties of the package, such as title and creator.</summary>
    public PackageProperties CoreDocumentProperties
    {
        get
        {
            CheckDisposed();
            return CurrentXpsManager.OpenPackage().PackageProperties;
        }
    }

    /// <summary>Gets a reader for the fixed document sequence of the package, or null when the package cannot be read or has no sequence.</summary>
    public IXpsFixedDocumentSequenceReader FixedDocumentSequenceReader
    {
        get
        {
            CheckDisposed();
            return IsReader && CurrentXpsManager.StartingPart is { } start ? new XpsFixedDocumentSequenceReaderWriter(CurrentXpsManager, null, start) : null;
        }
    }

    /// <summary>Gets a value indicating whether the package can be read.</summary>
    public bool IsReader
    {
        get
        {
            CheckDisposed();
            return CurrentXpsManager.IsReader;
        }
    }

    /// <summary>Gets a value indicating whether the document may be signed: none of its XML parts uses markup compatibility.</summary>
    /// <remarks>A package without a readable fixed document sequence has no XML parts to violate the signing policy and is signable.</remarks>
    public bool IsSignable
    {
        get
        {
            CheckDisposed();
            return FixedDocumentSequenceReader is not XpsFixedDocumentSequenceReaderWriter sequence || !UsesMarkupCompatibility(sequence);
        }
    }

    /// <summary>Gets a value indicating whether the package can be written.</summary>
    public bool IsWriter
    {
        get
        {
            CheckDisposed();
            return CurrentXpsManager.IsWriter;
        }
    }

    /// <summary>Gets the signatures.</summary>
    public ReadOnlyCollection<XpsDigitalSignature> Signatures { get; }

    /// <summary>Gets or sets the thumbnail image of the package.</summary>
    public XpsThumbnail Thumbnail
    {
        get
        {
            CheckDisposed();
            return _thumbnail ??= CurrentXpsManager.EnsureThumbnail(this, null);
        }

        set
        {
            CheckDisposed();
            _thumbnail = value;
        }
    }

    /// <summary>Adds the fixed document sequence of the package and returns a writer for it.</summary>
    /// <returns>The writer of the new sequence.</returns>
    /// <exception cref="XpsPackagingException">The package already has a fixed document sequence, or cannot be written.</exception>
    public IXpsFixedDocumentSequenceWriter AddFixedDocumentSequence()
    {
        CheckDisposed();
        var manager = CurrentXpsManager;
        if (!manager.Streaming && manager.StartingPart is not null)
        {
            throw new XpsPackagingException(XpsMessages.AlreadyHasRootSequenceOrDocument);
        }

        var part = manager.GenerateUniquePart(XpsNames.DocumentSequenceContentType);
        manager.SetStartingPart(part);
        return new XpsFixedDocumentSequenceReaderWriter(manager, this, part);
    }

    /// <summary>Adds a thumbnail image to the package.</summary>
    /// <param name="imageType">The image type, which must be JPEG or PNG.</param>
    /// <returns>The new thumbnail, whose stream receives the image data.</returns>
    /// <exception cref="XpsPackagingException">The package already has a thumbnail, or the image type is not supported.</exception>
    public XpsThumbnail AddThumbnail(XpsImageType imageType)
    {
        CheckDisposed();
        _thumbnail = CurrentXpsManager.AddThumbnail(imageType, this, Thumbnail);
        _ = CurrentXpsManager.OpenPackage().CreateRelationship(_thumbnail.Uri, TargetMode.Internal, XpsNames.ThumbnailRelationship);
        return _thumbnail;
    }

    /// <summary>Closes the document. A package the document opened by path is flushed and closed; a package the caller supplied is flushed.</summary>
    public void Close() => Dispose(true);

    /// <summary>Performs the remove signature operation.</summary>
    /// <param name="signature">The signature.</param>
    public void RemoveSignature(XpsDigitalSignature signature) => throw new NotSupportedException("XpsDocument.RemoveSignature is not implemented by RPF yet.");

    /// <summary>Performs the sign digitally operation.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <param name="embedCertificate">The embed certificate.</param>
    /// <param name="restrictions">The restrictions.</param>
    /// <returns>The xps digital signature.</returns>
    public XpsDigitalSignature SignDigitally(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions) =>
        throw new NotSupportedException("XpsDocument.SignDigitally(X509Certificate, Boolean, XpsDigSigPartAlteringRestrictions) is not implemented by RPF yet.");

    /// <summary>Performs the sign digitally operation.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <param name="embedCertificate">The embed certificate.</param>
    /// <param name="restrictions">The restrictions.</param>
    /// <param name="id">The id.</param>
    /// <returns>The xps digital signature.</returns>
    public XpsDigitalSignature SignDigitally(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions, Guid id) =>
        throw new NotSupportedException("XpsDocument.SignDigitally(X509Certificate, Boolean, XpsDigSigPartAlteringRestrictions, Guid) is not implemented by RPF yet.");

    /// <summary>Performs the sign digitally operation.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <param name="embedCertificate">The embed certificate.</param>
    /// <param name="restrictions">The restrictions.</param>
    /// <param name="id">The id.</param>
    /// <param name="testIsSignable">The test is signable.</param>
    /// <returns>The xps digital signature.</returns>
    public XpsDigitalSignature SignDigitally(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions, Guid id, bool testIsSignable) =>
        throw new NotSupportedException("XpsDocument.SignDigitally(5 parameters) is not implemented by RPF yet.");

    /// <inheritdoc/>
    void INode.Flush()
    {
    }

    /// <inheritdoc/>
    void INode.CommitInternal() => Close();

    /// <inheritdoc/>
    PackagePart INode.GetPart() => null;

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    internal override void CommitInternal()
    {
        if (CurrentXpsManager is null)
        {
            throw new InvalidOperationException(XpsMessages.DocumentWasClosed);
        }

        base.CommitInternal();
    }

    /// <summary>Closes the document once.</summary>
    /// <param name="disposing">True when called from <see cref="Close"/> or from <see cref="IDisposable.Dispose"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _thumbnail = null;
            CurrentXpsManager.Close();
            CommitInternal();
        }

        _disposed = true;
    }

    /// <summary>Determines whether any XML part of a sequence uses markup compatibility or is not well-formed.</summary>
    /// <param name="sequence">The fixed document sequence.</param>
    /// <returns>Whether a part keeps the document from being signed.</returns>
    private static bool UsesMarkupCompatibility(XpsFixedDocumentSequenceReaderWriter sequence)
    {
        var xmlParts = new List<PackagePart>();
        sequence.CollectXmlPartsAndDependents(xmlParts);
        foreach (var part in xmlParts)
        {
            if (UsesMarkupCompatibility(part))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether an XML part uses the markup compatibility namespace or is not well-formed.</summary>
    /// <param name="part">The XML part.</param>
    /// <returns>Whether the part keeps the document from being signed.</returns>
    private static bool UsesMarkupCompatibility(PackagePart part)
    {
        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        if (stream.Length == 0)
        {
            return false;
        }

        try
        {
            using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            var hasMore = true;
            while (hasMore)
            {
                hasMore = reader.Read();
            }

            return reader.NameTable.Get(XpsNames.MarkupCompatibilityNamespace) is not null;
        }
        catch (XmlException)
        {
            return true;
        }
    }

    /// <summary>Fails when the document has been closed.</summary>
    private void CheckDisposed() => ObjectDisposedException.ThrowIf(_disposed, typeof(XpsDocument));
}
