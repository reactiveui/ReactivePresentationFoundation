// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsLiterals.cs.
namespace System.Windows.Xps.Packaging;

/// <summary>The content types, relationship types and markup names of the XPS package format.</summary>
internal static class XpsNames
{
    /// <summary>The content type of a fixed document sequence part.</summary>
    internal const string DocumentSequenceContentType = "application/vnd.ms-package.xps-fixeddocumentsequence+xml";

    /// <summary>The content type of a fixed document part.</summary>
    internal const string FixedDocumentContentType = "application/vnd.ms-package.xps-fixeddocument+xml";

    /// <summary>The content type of a fixed page part.</summary>
    internal const string FixedPageContentType = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>The content type of a document structure part.</summary>
    internal const string DocumentStructureContentType = "application/vnd.ms-package.xps-documentstructure+xml";

    /// <summary>The content type of a story fragments part.</summary>
    internal const string StoryFragmentsContentType = "application/vnd.ms-package.xps-storyfragments+xml";

    /// <summary>The content type of a print ticket part.</summary>
    internal const string PrintTicketContentType = "application/vnd.ms-printing.printticket+xml";

    /// <summary>The content type WPF gives a resource of no specific kind.</summary>
    internal const string ResourceContentType = "application/resource-PLACEHOLDER";

    /// <summary>The content type of a font part.</summary>
    internal const string FontContentType = "application/vnd.ms-opentype";

    /// <summary>The content type of an obfuscated font part.</summary>
    internal const string ObfuscatedFontContentType = "application/vnd.ms-package.obfuscated-opentype";

    /// <summary>The content type of a color profile part.</summary>
    internal const string ColorContextContentType = "application/vnd.ms-color.iccprofile";

    /// <summary>The content type of a resource dictionary part.</summary>
    internal const string ResourceDictionaryContentType = "application/vnd.ms-package.xps-resourcedictionary+xml";

    /// <summary>The content type of a signature definitions part.</summary>
    internal const string SignatureDefinitionsContentType = "application/xml";

    /// <summary>The content type of a JPEG image part.</summary>
    internal const string JpgContentType = "image/jpeg";

    /// <summary>The content type of a PNG image part.</summary>
    internal const string PngContentType = "image/png";

    /// <summary>The content type of a TIFF image part.</summary>
    internal const string TifContentType = "image/tiff";

    /// <summary>The content type of an HD Photo image part.</summary>
    internal const string WdpContentType = "image/vnd.ms-photo";

    /// <summary>The relationship from the package to its fixed document sequence.</summary>
    internal const string StartingPartRelationship = "http://schemas.microsoft.com/xps/2005/06/fixedrepresentation";

    /// <summary>The relationship from a page to a resource it needs.</summary>
    internal const string ResourceRelationship = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    /// <summary>The relationship from a document to a font with restricted embedding rights.</summary>
    internal const string RestrictedFontRelationship = "http://schemas.microsoft.com/xps/2005/06/restricted-font";

    /// <summary>The relationship from a document to its structure.</summary>
    internal const string StructureRelationship = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The relationship from a page to its story fragments.</summary>
    internal const string StoryFragmentsRelationship = "http://schemas.microsoft.com/xps/2005/06/storyfragments";

    /// <summary>The relationship from a part to its print ticket.</summary>
    internal const string PrintTicketRelationship = "http://schemas.microsoft.com/xps/2005/06/printticket";

    /// <summary>The relationship from a document to its signature definitions.</summary>
    internal const string SignatureDefinitionsRelationship = "http://schemas.microsoft.com/xps/2005/06/signature-definitions";

    /// <summary>The relationship from a part or the package to its thumbnail.</summary>
    internal const string ThumbnailRelationship = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/thumbnail";

    /// <summary>The relationship from the package to its core properties.</summary>
    internal const string CorePropertiesRelationship = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties";

    /// <summary>The relationship from the signature origin to a signature.</summary>
    internal const string DigitalSignatureRelationship = "http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/signature";

    /// <summary>The namespace of the fixed document sequence and fixed document markup.</summary>
    internal const string DocumentNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The namespace of the signature definitions markup.</summary>
    internal const string SignatureDefinitionsNamespace = "http://schemas.microsoft.com/xps/2005/06/signature-definitions";

    /// <summary>The markup compatibility namespace, which a signable document must not use.</summary>
    internal const string MarkupCompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The root element of a fixed document sequence.</summary>
    internal const string FixedDocumentSequence = "FixedDocumentSequence";

    /// <summary>The element that refers to a document of a sequence.</summary>
    internal const string DocumentReference = "DocumentReference";

    /// <summary>The root element of a fixed document.</summary>
    internal const string FixedDocument = "FixedDocument";

    /// <summary>The element that refers to a page of a document.</summary>
    internal const string PageContent = "PageContent";

    /// <summary>The attribute that holds the target of a document or page reference.</summary>
    internal const string Source = "Source";

    /// <summary>The element that holds the resources of a fixed page.</summary>
    internal const string PageResources = "FixedPage.Resources";

    /// <summary>The resource dictionary element.</summary>
    internal const string ResourceDictionary = "ResourceDictionary";

    /// <summary>The root element of a signature definitions part.</summary>
    internal const string SignatureDefinitions = "SignatureDefinitions";

    /// <summary>The element of one signature definition.</summary>
    internal const string SignatureDefinition = "SignatureDefinition";

    /// <summary>The file extension of an obfuscated font.</summary>
    internal const string ObfuscatedFontExtension = ".ODTTF";

    /// <summary>The file extension of a JPEG image.</summary>
    internal const string JpgExtension = "jpg";

    /// <summary>The file extension of a PNG image.</summary>
    internal const string PngExtension = "png";

    /// <summary>The file extension of a TIFF image.</summary>
    internal const string TifExtension = "tif";

    /// <summary>The file extension of an HD Photo image.</summary>
    internal const string WdpExtension = "wdp";

    /// <summary>Compares two content types by type and subtype, ignoring case and parameters.</summary>
    /// <param name="contentType">The first content type.</param>
    /// <param name="other">The second content type.</param>
    /// <returns>Whether both name the same type and subtype.</returns>
    internal static bool SameContentType(string? contentType, string other)
    {
        var first = contentType.AsSpan();
        var parameters = first.IndexOf(';');
        first = (parameters < 0 ? first : first[..parameters]).Trim();
        return first.Equals(other, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Determines whether a content type is one of the image types XPS supports.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>Whether the type is JPEG, PNG, TIFF or HD Photo.</returns>
    internal static bool IsSupportedImage(string? contentType) =>
        SameContentType(contentType, JpgContentType) || SameContentType(contentType, PngContentType) ||
        SameContentType(contentType, TifContentType) || SameContentType(contentType, WdpContentType);

    /// <summary>Maps an image type to its content type.</summary>
    /// <param name="imageType">The image type.</param>
    /// <returns>The content type, or an empty string for an undefined image type.</returns>
    internal static string ImageContentType(XpsImageType imageType) => imageType switch
    {
        XpsImageType.JpegImageType => JpgContentType,
        XpsImageType.PngImageType => PngContentType,
        XpsImageType.TiffImageType => TifContentType,
        XpsImageType.WdpImageType => WdpContentType,
        _ => string.Empty,
    };
}
