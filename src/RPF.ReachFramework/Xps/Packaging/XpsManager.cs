// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsManager.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace System.Windows.Xps.Packaging;

/// <summary>Creates and finds the parts and relationships of an XPS package. Every XPS part type works through this class.</summary>
internal sealed class XpsManager : IDisposable
{
    /// <summary>The counter key of fixed document parts.</summary>
    private const string FixedDocumentKey = "FixedDocument";

    /// <summary>The counter key of fixed page parts.</summary>
    private const string FixedPageKey = "FixedPage";

    /// <summary>The counter key of image parts.</summary>
    private const string ImageKey = "Image";

    /// <summary>Guards the reference counts of the packages opened by path.</summary>
    private static readonly Lock ReferenceLock = new();

    /// <summary>The number of managers that share each package opened by path.</summary>
    private static readonly Dictionary<Uri, int> PackageReferences = [];

    /// <summary>The next number for each kind of part that is numbered.</summary>
    private readonly Dictionary<string, int> _counters = [with(StringComparer.Ordinal)];

    /// <summary>The parts that were created or looked up through this manager.</summary>
    private readonly Dictionary<Uri, PackagePart> _cachedParts = [];

    /// <summary>The compression applied to parts other than images.</summary>
    private readonly CompressionOption _compressionOption;

    /// <summary>The location of a package this manager opened by path; null for a package the caller supplied.</summary>
    private readonly Uri? _uri;

    /// <summary>Stores the package; null once the manager is closed.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "A package the caller supplied stays the caller's to close, as in WPF; a package opened by path is closed in Close.")]
    private Package? _package;

    /// <summary>Initializes a new instance of the <see cref="XpsManager"/> class over a package the caller owns.</summary>
    /// <param name="package">The package.</param>
    /// <param name="compressionOption">The compression applied to parts other than images.</param>
    internal XpsManager(Package? package, CompressionOption compressionOption)
    {
        _package = package;
        _compressionOption = compressionOption;
    }

    /// <summary>Initializes a new instance of the <see cref="XpsManager"/> class over a package file, which the manager opens and closes.</summary>
    /// <param name="path">The path of the package file.</param>
    /// <param name="packageAccess">The access the package is opened with.</param>
    /// <param name="compressionOption">The compression applied to parts other than images.</param>
    internal XpsManager(string path, FileAccess packageAccess, CompressionOption compressionOption)
    {
        var uri = new Uri(path, UriKind.RelativeOrAbsolute);
        _uri = uri.IsAbsoluteUri ? uri : new Uri(new Uri($"{Directory.GetCurrentDirectory()}/"), path);
        _compressionOption = compressionOption;
        _package = AcquirePackage(_uri, path, packageAccess, out var streaming);
        Streaming = streaming;
    }

    /// <summary>Gets a value indicating whether the package was opened for writing only, where parts are written once and in order.</summary>
    internal bool Streaming { get; }

    /// <summary>Gets a value indicating whether the package can be written.</summary>
    internal bool IsWriter => _package is not null && _package.FileOpenAccess != FileAccess.Read;

    /// <summary>Gets a value indicating whether the package can be read.</summary>
    internal bool IsReader => _package is not null && _package.FileOpenAccess != FileAccess.Write;

    /// <summary>Gets the package; null once the manager is closed.</summary>
    internal Package? Package => _package;

    /// <summary>Gets the fixed document sequence part the package starts with.</summary>
    internal PackagePart? StartingPart => _package is null ? null : FindStartingPart(_package);

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Writes the path from one part to another as a relative URI.</summary>
    /// <param name="baseUri">The part the path starts from.</param>
    /// <param name="fileUri">The part the path leads to.</param>
    /// <returns>The escaped relative path.</returns>
    internal static string MakeRelativePath(Uri baseUri, Uri fileUri)
    {
        var anchor = new Uri("http://dummy");
        var from = baseUri.IsAbsoluteUri ? baseUri : new Uri(anchor, baseUri);
        var to = fileUri.IsAbsoluteUri ? fileUri : new Uri(anchor, fileUri);
        var relative = from.MakeRelativeUri(to);
        var unescaped = new Uri(relative.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped), UriKind.RelativeOrAbsolute);
        return unescaped.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
    }

    /// <summary>Makes a part the fixed document sequence the package starts with.</summary>
    /// <param name="part">The fixed document sequence part.</param>
    internal void SetStartingPart(PackagePart part)
    {
        var package = OpenPackage();
        if (!Streaming && FindStartingPart(package) is not null)
        {
            throw new XpsPackagingException(XpsMessages.AlreadyHasStartingPart);
        }

        if (package.FileOpenAccess == FileAccess.Read)
        {
            throw new IOException(XpsMessages.CannotModifyReadOnlyContainer);
        }

        ArgumentNullException.ThrowIfNull(part);
        if (part.Package != package)
        {
            throw new ArgumentException(XpsMessages.PartFromDifferentContainer, nameof(part));
        }

        _ = package.CreateRelationship(part.Uri, TargetMode.Internal, XpsNames.StartingPartRelationship);
    }

    /// <summary>Gets the package, failing when the manager is closed.</summary>
    /// <returns>The package.</returns>
    internal Package OpenPackage()
    {
        ObjectDisposedException.ThrowIf(_package is null, typeof(XpsManager));
        return _package;
    }

    /// <summary>Creates a part with a given name.</summary>
    /// <param name="contentType">The content type of the part.</param>
    /// <param name="partUri">The name of the part.</param>
    /// <returns>The new part.</returns>
    internal PackagePart GeneratePart(string contentType, Uri partUri)
    {
        var package = OpenPackage();
        if (!IsWriter)
        {
            throw new XpsPackagingException(XpsMessages.OnlyWriters);
        }

        ArgumentNullException.ThrowIfNull(contentType);
        if (contentType.Length == 0)
        {
            throw new ArgumentException(XpsMessages.InvalidContentType(contentType), nameof(contentType));
        }

        // Images are already compressed.
        var compression = XpsNames.IsSupportedImage(contentType) ? CompressionOption.NotCompressed : _compressionOption;
        var part = package.CreatePart(partUri, contentType, compression);
        _cachedParts[partUri] = part;
        return part;
    }

    /// <summary>Creates a part with a generated name that suits its content type.</summary>
    /// <param name="contentType">The content type of the part.</param>
    /// <returns>The new part.</returns>
    internal PackagePart GenerateUniquePart(string contentType)
    {
        _ = OpenPackage();
        if (!IsWriter)
        {
            throw new XpsPackagingException(XpsMessages.OnlyWriters);
        }

        ArgumentNullException.ThrowIfNull(contentType);
        if (contentType.Length == 0)
        {
            throw new ArgumentException(XpsMessages.InvalidType, nameof(contentType));
        }

        return GeneratePart(contentType, GenerateUniqueUri(contentType));
    }

    /// <summary>Creates a part for an obfuscated font, named by a new GUID.</summary>
    /// <returns>The new part.</returns>
    internal PackagePart GenerateObfuscatedFontPart()
    {
        var package = OpenPackage();
        if (!IsWriter)
        {
            throw new XpsPackagingException(XpsMessages.OnlyWriters);
        }

        var partUri = PackUriHelper.CreatePartUri(new($"/Resources/{Guid.NewGuid()}{XpsNames.ObfuscatedFontExtension}", UriKind.Relative));
        var part = package.CreatePart(partUri, XpsNames.ObfuscatedFontContentType, _compressionOption);
        _cachedParts[partUri] = part;
        return part;
    }

    /// <summary>Gets a part by name.</summary>
    /// <param name="uri">The name of the part.</param>
    /// <returns>The part, or null when the package has no such part.</returns>
    internal PackagePart? GetPart(Uri uri)
    {
        var package = OpenPackage();
        if (_cachedParts.TryGetValue(uri, out var cached))
        {
            return cached;
        }

        if (!package.PartExists(uri))
        {
            return null;
        }

        var part = package.GetPart(uri);
        _cachedParts[uri] = part;
        return part;
    }

    /// <summary>Reads the print ticket related to a part.</summary>
    /// <param name="partUri">The name of the part.</param>
    /// <returns>The print ticket, or null when the part has none.</returns>
    internal PrintTicket? EnsurePrintTicket(Uri partUri)
    {
        if (FindRelatedPart(OpenPackage().GetPart(partUri), XpsNames.PrintTicketRelationship, XpsMessages.MoreThanOnePrintTicketPart) is not { } ticketPart)
        {
            return null;
        }

        using var stream = ticketPart.GetStream(FileMode.Open, FileAccess.Read);
        return new(stream);
    }

    /// <summary>Writes a print ticket part for a sequence, a document or a page and relates it to the node's part.</summary>
    /// <param name="relatedNode">The sequence, document or page.</param>
    /// <param name="part">The part of the node.</param>
    /// <param name="printTicket">The print ticket to write.</param>
    internal void WritePrintTicket(XpsPartBase relatedNode, PackagePart part, PrintTicket printTicket)
    {
        ArgumentNullException.ThrowIfNull(relatedNode);
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(printTicket);
        var ticketPart = GeneratePart(XpsNames.PrintTicketContentType, GeneratePrintTicketUri(relatedNode));
        _ = part.CreateRelationship(new(MakeRelativePath(part.Uri, ticketPart.Uri), UriKind.Relative), TargetMode.Internal, XpsNames.PrintTicketRelationship);
        using var stream = ticketPart.GetStream(OpenPackage().FileOpenAccess == FileAccess.Write ? FileMode.Create : FileMode.OpenOrCreate);
        printTicket.SaveTo(stream);
    }

    /// <summary>Writes an empty print ticket for a node of a write-only package, which a consumer expects for every node.</summary>
    /// <param name="relatedNode">The sequence, document or page.</param>
    /// <param name="part">The part of the node.</param>
    internal void WriteEmptyPrintTicket(XpsPartBase relatedNode, PackagePart part)
    {
        ArgumentNullException.ThrowIfNull(relatedNode);
        ArgumentNullException.ThrowIfNull(part);
        if (!Streaming)
        {
            return;
        }

        WritePrintTicket(relatedNode, part, new());
    }

    /// <summary>Finds the thumbnail part of a part or of the package.</summary>
    /// <param name="parent">The part, or null for the package.</param>
    /// <returns>The thumbnail part, or null.</returns>
    internal PackagePart? GetThumbnailPart(PackagePart? parent)
    {
        var package = OpenPackage();
        return parent is not null
            ? FindRelatedPart(parent, XpsNames.ThumbnailRelationship, XpsMessages.MoreThanOneThumbnailPart)
            : ResolveSingle(package, package.GetRelationshipsByType(XpsNames.ThumbnailRelationship), XpsMessages.MoreThanOneThumbnailPart);
    }

    /// <summary>Creates a thumbnail for a node that has none.</summary>
    /// <param name="imageType">The image type, which must be JPEG or PNG.</param>
    /// <param name="parent">The node the thumbnail belongs to.</param>
    /// <param name="oldThumbnail">The thumbnail the node already has, if any.</param>
    /// <returns>The new thumbnail. The caller relates it to its part.</returns>
    internal XpsThumbnail AddThumbnail(XpsImageType imageType, INode parent, XpsThumbnail? oldThumbnail)
    {
        if (oldThumbnail is not null)
        {
            throw new XpsPackagingException(XpsMessages.AlreadyHasThumbnail);
        }

        if (imageType is not (XpsImageType.JpegImageType or XpsImageType.PngImageType))
        {
            throw new XpsPackagingException(XpsMessages.UnsupportedThumbnailImageType);
        }

        return new(this, parent, GenerateUniquePart(XpsNames.ImageContentType(imageType)));
    }

    /// <summary>Wraps the existing thumbnail of a part or of the package.</summary>
    /// <param name="parent">The node the thumbnail belongs to.</param>
    /// <param name="part">The part of the node, or null for the package.</param>
    /// <returns>The thumbnail, or null when there is none.</returns>
    internal XpsThumbnail? EnsureThumbnail(INode parent, PackagePart? part) =>
        GetThumbnailPart(part) is { } thumbnailPart ? new(this, parent, thumbnailPart) : null;

    /// <summary>Finds the signature definitions part of a document.</summary>
    /// <param name="documentUri">The name of the document part.</param>
    /// <returns>The signature definitions part, or null.</returns>
    internal PackagePart? GetSignatureDefinitionPart(Uri documentUri) =>
        FindRelatedPart(OpenPackage().GetPart(documentUri), XpsNames.SignatureDefinitionsRelationship, XpsMessages.MoreThanOneSigDefParts);

    /// <summary>Gets the signature definitions part of a document, creating it when the document has none.</summary>
    /// <param name="documentPart">The document part.</param>
    /// <returns>The signature definitions part.</returns>
    internal PackagePart AddSignatureDefinitionPart(PackagePart documentPart)
    {
        if (GetSignatureDefinitionPart(documentPart.Uri) is { } existing)
        {
            return existing;
        }

        var part = GenerateUniquePart(XpsNames.SignatureDefinitionsContentType);
        _ = documentPart.CreateRelationship(part.Uri, TargetMode.Internal, XpsNames.SignatureDefinitionsRelationship);
        return part;
    }

    /// <summary>Finds the core properties part of the package.</summary>
    /// <returns>The core properties part, or null.</returns>
    internal PackagePart? GetDocumentPropertiesPart()
    {
        var package = OpenPackage();
        return ResolveSingle(package, package.GetRelationshipsByType(XpsNames.CorePropertiesRelationship), XpsMessages.MoreThanOneMetaDataParts);
    }

    /// <summary>Gets the name of the signature origin part of the package.</summary>
    /// <returns>The name of the existing origin part, or the name a new one would get.</returns>
    internal Uri GetSignatureOriginUri() => new PackageDigitalSignatureManager(OpenPackage()).SignatureOrigin;

    /// <summary>Signs parts and relationships of the package.</summary>
    /// <param name="parts">The names of the parts to sign.</param>
    /// <param name="certificate">The certificate of the signer, with its private key.</param>
    /// <param name="embedCertificate">Whether the certificate is stored in the package.</param>
    /// <param name="relationshipSelectors">The relationships to sign.</param>
    /// <param name="id">The identifier of the signature, or null.</param>
    /// <returns>The package signature.</returns>
    internal PackageDigitalSignature Sign(
        IEnumerable<Uri> parts,
        X509Certificate certificate,
        bool embedCertificate,
        IEnumerable<PackageRelationshipSelector> relationshipSelectors,
        string? id)
    {
        var manager = new PackageDigitalSignatureManager(OpenPackage())
        {
            CertificateOption = embedCertificate ? CertificateEmbeddingOption.InCertificatePart : CertificateEmbeddingOption.NotEmbedded,
        };
        return id is null ? manager.Sign(parts, certificate, relationshipSelectors) : manager.Sign(parts, certificate, relationshipSelectors, id);
    }

    /// <summary>Names the document structure part of the document that is being written.</summary>
    /// <returns>The part name.</returns>
    internal Uri CreateStructureUri() => new($"/Documents/{CurrentDocumentNumber()}/Structure/DocStructure.struct", UriKind.Relative);

    /// <summary>Names the story fragments part of a page of the document that is being written.</summary>
    /// <param name="pageNumber">The number of the page.</param>
    /// <returns>The part name.</returns>
    internal Uri CreateFragmentUri(int pageNumber) =>
        new(string.Create(CultureInfo.InvariantCulture, $"/Documents/{CurrentDocumentNumber()}/Structure/Fragments/{pageNumber}.frag"), UriKind.Relative);

    /// <summary>Flushes a writable package and releases it. A package opened by path is closed with its last manager.</summary>
    internal void Close()
    {
        if (_package is not { } package)
        {
            return;
        }

        if (IsWriter)
        {
            package.Flush();
        }

        if (_uri is not null)
        {
            ReleasePackage(_uri, package);
        }

        _package = null;
        _cachedParts.Clear();
        _counters.Clear();
    }

    /// <summary>Finds the fixed document sequence part a package starts with.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The starting part, or null.</returns>
    private static PackagePart? FindStartingPart(Package package) =>
        ResolveSingle(package, package.GetRelationshipsByType(XpsNames.StartingPartRelationship), XpsMessages.MoreThanOneStartingParts);

    /// <summary>Resolves the target of the only relationship in a set.</summary>
    /// <param name="package">The package.</param>
    /// <param name="relationships">The relationships of one type.</param>
    /// <param name="tooManyMessage">The message used when there is more than one relationship.</param>
    /// <returns>The target part, or null when there is no relationship or the target does not exist.</returns>
    private static PackagePart? ResolveSingle(Package package, PackageRelationshipCollection relationships, string tooManyMessage)
    {
        PackageRelationship? single = null;
        foreach (var relationship in relationships)
        {
            if (single is not null)
            {
                throw new InvalidDataException(tooManyMessage);
            }

            single = relationship;
        }

        if (single is null)
        {
            return null;
        }

        var target = PackUriHelper.ResolvePartUri(single.SourceUri, single.TargetUri);
        return package.PartExists(target) ? package.GetPart(target) : null;
    }

    /// <summary>Finds the only part a part is related to by a relationship type.</summary>
    /// <param name="source">The source part.</param>
    /// <param name="relationshipType">The relationship type.</param>
    /// <param name="tooManyMessage">The message used when there is more than one relationship.</param>
    /// <returns>The related part, or null.</returns>
    private static PackagePart? FindRelatedPart(PackagePart source, string relationshipType, string tooManyMessage) =>
        ResolveSingle(source.Package, source.GetRelationshipsByType(relationshipType), tooManyMessage);

    /// <summary>Opens a package file, or shares the package another manager already opened for the same file.</summary>
    /// <param name="uri">The absolute location of the file.</param>
    /// <param name="path">The path of the file.</param>
    /// <param name="packageAccess">The requested access.</param>
    /// <param name="streaming">Receives whether the package was created for writing only.</param>
    /// <returns>The package.</returns>
    private static Package AcquirePackage(Uri uri, string path, FileAccess packageAccess, out bool streaming)
    {
        streaming = false;
        lock (ReferenceLock)
        {
            if (PackageStore.GetPackage(uri) is { } shared)
            {
                // Only readers can share a package.
                if (packageAccess != FileAccess.Read || shared.FileOpenAccess != FileAccess.Read)
                {
                    throw new UnauthorizedAccessException();
                }

                PackageReferences[uri] = PackageReferences.GetValueOrDefault(uri) + 1;
                return shared;
            }

            streaming = packageAccess == FileAccess.Write;
            var package = OpenFile(path, packageAccess);
            PackageReferences[uri] = 1;
            PackageStore.AddPackage(uri, package);
            return package;
        }
    }

    /// <summary>Opens a package file with the sharing WPF uses for the requested access.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="packageAccess">The requested access.</param>
    /// <returns>The package.</returns>
    private static Package OpenFile(string path, FileAccess packageAccess)
    {
        if (packageAccess == FileAccess.Write)
        {
            return System.IO.Packaging.Package.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        }

        return packageAccess == FileAccess.Read
            ? System.IO.Packaging.Package.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : System.IO.Packaging.Package.Open(path, FileMode.OpenOrCreate, packageAccess, FileShare.None);
    }

    /// <summary>Drops one reference to a package opened by path and closes the package with its last reference.</summary>
    /// <param name="uri">The absolute location of the file.</param>
    /// <param name="package">The package.</param>
    private static void ReleasePackage(Uri uri, Package package)
    {
        lock (ReferenceLock)
        {
            var references = PackageReferences.GetValueOrDefault(uri) - 1;
            if (references > 0)
            {
                PackageReferences[uri] = references;
                return;
            }

            _ = PackageReferences.Remove(uri);
            PackageStore.RemovePackage(uri);
            package.Close();
        }
    }

    /// <summary>Maps an image content type to its file extension.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>The extension; PNG for a type that is not a supported image.</returns>
    private static string ImageExtension(string contentType)
    {
        if (XpsNames.SameContentType(contentType, XpsNames.JpgContentType))
        {
            return XpsNames.JpgExtension;
        }

        if (XpsNames.SameContentType(contentType, XpsNames.TifContentType))
        {
            return XpsNames.TifExtension;
        }

        return XpsNames.SameContentType(contentType, XpsNames.WdpContentType) ? XpsNames.WdpExtension : XpsNames.PngExtension;
    }

    /// <summary>Maps a content type to the key its parts are counted under.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>The key.</returns>
    private static string CounterKeyOf(string contentType)
    {
        ReadOnlySpan<(string ContentType, string Key)> known =
        [
            (XpsNames.DocumentSequenceContentType, XpsNames.FixedDocumentSequence),
            (XpsNames.FixedDocumentContentType, FixedDocumentKey),
            (XpsNames.FixedPageContentType, FixedPageKey),
            (XpsNames.DocumentStructureContentType, "DocumentStructure"),
            (XpsNames.PrintTicketContentType, nameof(PrintTicket)),
            (XpsNames.FontContentType, "Font"),
            (XpsNames.ColorContextContentType, "ColorContext"),
            (XpsNames.ResourceDictionaryContentType, XpsNames.ResourceDictionary),
        ];
        foreach (var (knownType, key) in known)
        {
            if (XpsNames.SameContentType(contentType, knownType))
            {
                return key;
            }
        }

        var slash = contentType.IndexOf('/', StringComparison.Ordinal);
        var subtypeEnd = contentType.IndexOf(';', StringComparison.Ordinal);
        var type = slash < 0 ? contentType : contentType[..slash];
        var subtype = contentType[(slash + 1)..(subtypeEnd < 0 ? contentType.Length : subtypeEnd)].Trim();
        return string.Equals(type.Trim(), ImageKey, StringComparison.OrdinalIgnoreCase) ? ImageKey : subtype;
    }

    /// <summary>Names the print ticket part of a sequence, a document or a page.</summary>
    /// <param name="relatedNode">The sequence, document or page.</param>
    /// <returns>The part name.</returns>
    private static Uri GeneratePrintTicketUri(XpsPartBase relatedNode)
    {
        var name = relatedNode switch
        {
            XpsFixedDocumentReaderWriter document => string.Create(CultureInfo.InvariantCulture, $"/Documents/{document.DocumentNumber}/Document_PT.xml"),
            XpsFixedPageReaderWriter page => string.Create(CultureInfo.InvariantCulture, $"/Documents/{page.Parent.DocumentNumber}/Page{page.PageNumber}_PT.xml"),
            _ => "/MetaData/Job_PT.xml",
        };
        return PackUriHelper.CreatePartUri(new(name, UriKind.Relative));
    }

    /// <summary>Gets the next number of a kind of part, starting at one.</summary>
    /// <param name="key">The counter key.</param>
    /// <returns>The next number.</returns>
    private int CounterOf(string key)
    {
        ref var counter = ref CollectionsMarshal.GetValueRefOrAddDefault(_counters, key, out var exists);
        if (!exists)
        {
            counter = 1;
        }

        return counter;
    }

    /// <summary>Gets the number of the document that is being written.</summary>
    /// <returns>The number of the last document that was named, or zero before the first.</returns>
    private int CurrentDocumentNumber() => _counters.TryGetValue(FixedDocumentKey, out var next) ? next - 1 : 0;

    /// <summary>Generates the name of a new part from its content type and the parts written so far.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>The part name.</returns>
    private Uri GenerateUniqueUri(string contentType)
    {
        var key = CounterKeyOf(contentType);
        var counter = CounterOf(key);
        var document = CurrentDocumentNumber();
        var unique = Guid.NewGuid();
        var name = key switch
        {
            XpsNames.FixedDocumentSequence => $"{key}.fdseq",
            FixedDocumentKey => string.Create(CultureInfo.InvariantCulture, $"/Documents/{counter}/FixedDocument.fdoc"),
            FixedPageKey => string.Create(CultureInfo.InvariantCulture, $"/Documents/{document}/Pages/{counter}.fpage"),
            "Font" => $"/Resources/{unique}.ttf",
            "ColorContext" => $"/Resources/{unique}.icc",
            XpsNames.ResourceDictionary => $"/Resources/{unique}.dict",
            ImageKey => $"/Resources/{unique}.{ImageExtension(contentType)}",
            _ => string.Create(CultureInfo.InvariantCulture, $"/{key}s/{key}_{counter}.xaml"),
        };
        if (key == FixedDocumentKey)
        {
            // The pages of a new document are numbered from one.
            _counters[FixedPageKey] = 1;
        }

        _counters[key] = counter + 1;
        return PackUriHelper.CreatePartUri(new(name, UriKind.Relative));
    }
}
