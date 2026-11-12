// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps document.</summary>
[SuppressMessage("Style", "SST1419", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Style", "RCS1043", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public partial class XpsDocument : XpsPartBase, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class.</summary>
    /// <param name="package">The package.</param>
    public XpsDocument(Package package)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class.</summary>
    /// <param name="package">The package.</param>
    /// <param name="compressionOption">The compression option.</param>
    public XpsDocument(Package package, CompressionOption compressionOption)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class.</summary>
    /// <param name="package">The package.</param>
    /// <param name="compressionOption">The compression option.</param>
    /// <param name="path">The path.</param>
    public XpsDocument(Package package, CompressionOption compressionOption, string path)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="packageAccess">The package access.</param>
    public XpsDocument(string path, FileAccess packageAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsDocument"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="packageAccess">The package access.</param>
    /// <param name="compressionOption">The compression option.</param>
    public XpsDocument(string path, FileAccess packageAccess, CompressionOption compressionOption)
    {
    }

    /// <summary>Gets the core document properties.</summary>
    public PackageProperties CoreDocumentProperties { get; }

    /// <summary>Gets the fixed document sequence reader.</summary>
    public IXpsFixedDocumentSequenceReader FixedDocumentSequenceReader { get; }

    /// <summary>Gets a value indicating whether is reader applies.</summary>
    public bool IsReader { get; }

    /// <summary>Gets a value indicating whether is signable applies.</summary>
    public bool IsSignable { get; }

    /// <summary>Gets a value indicating whether is writer applies.</summary>
    public bool IsWriter { get; }

    /// <summary>Gets the signatures.</summary>
    public ReadOnlyCollection<XpsDigitalSignature> Signatures { get; }

    /// <summary>Gets or sets the thumbnail.</summary>
    public XpsThumbnail Thumbnail { get; set; }

    /// <summary>Performs the add fixed document sequence operation.</summary>
    /// <returns>The i xps fixed document sequence writer.</returns>
    public IXpsFixedDocumentSequenceWriter AddFixedDocumentSequence() => throw new NotSupportedException("XpsDocument.AddFixedDocumentSequence is not implemented by RPF yet.");

    /// <summary>Performs the add thumbnail operation.</summary>
    /// <param name="imageType">The image type.</param>
    /// <returns>The xps thumbnail.</returns>
    public XpsThumbnail AddThumbnail(XpsImageType imageType) => throw new NotSupportedException("XpsDocument.AddThumbnail is not implemented by RPF yet.");

    /// <summary>Performs the close operation.</summary>
    public void Close() => throw new NotSupportedException("XpsDocument.Close is not implemented by RPF yet.");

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

    /// <summary>Performs the dispose operation.</summary>
    /// <param name="disposing">The disposing.</param>
    protected virtual void Dispose(bool disposing)
    {
    }

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
