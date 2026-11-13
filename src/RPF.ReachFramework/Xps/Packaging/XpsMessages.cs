// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Xps.Packaging;

/// <summary>The messages of the XPS packaging exceptions, as WPF words them.</summary>
internal static class XpsMessages
{
    /// <summary>A second root sequence was requested.</summary>
    internal const string AlreadyHasRootSequenceOrDocument = "Package already has a root DocumentSequence or FixedDocument.";

    /// <summary>A second starting part was set.</summary>
    internal const string AlreadyHasStartingPart = "Container already has Starting Part.";

    /// <summary>A second thumbnail was requested.</summary>
    internal const string AlreadyHasThumbnail = "PackagePart already has associated Thumbnail.";

    /// <summary>A read-only package was modified.</summary>
    internal const string CannotModifyReadOnlyContainer = "Cannot modify read-only container.";

    /// <summary>Parts were flushed while a page or a resource was still open.</summary>
    internal const string DependentsNotCommitted = "Not all opened dependents were committed.";

    /// <summary>The document was used after it was closed.</summary>
    internal const string DocumentWasClosed = "XPS document was closed.";

    /// <summary>A document part could not be found.</summary>
    internal const string InvalidDocUri = "Document PackagePart URI is not valid.";

    /// <summary>The starting part is not a fixed document sequence.</summary>
    internal const string InvalidStartingPart = "Starting Part is not a valid Package root.";

    /// <summary>A type string is empty.</summary>
    internal const string InvalidType = "String passed for type is not valid.";

    /// <summary>A document has several document structures.</summary>
    internal const string MoreThanOneDocStructure = "FixedDocument has more than one related document structure.";

    /// <summary>The package has several core properties parts.</summary>
    internal const string MoreThanOneMetaDataParts = "Container has more than one Core Properties relationship.";

    /// <summary>A part has several print tickets.</summary>
    internal const string MoreThanOnePrintTicketPart = "PackagePart has more than one Print Ticket relationship.";

    /// <summary>A document has several signature definition parts.</summary>
    internal const string MoreThanOneSigDefParts = "Document has more than one Signature Definition relationship.";

    /// <summary>The package has several starting parts.</summary>
    internal const string MoreThanOneStartingParts = "Container has more than one Starting Part relationship.";

    /// <summary>A page has several story fragments.</summary>
    internal const string MoreThanOneStoryFragment = "FixedPage has more than one related story fragment.";

    /// <summary>A part has several thumbnails.</summary>
    internal const string MoreThanOneThumbnailPart = "Document has more than one Thumbnail relationship.";

    /// <summary>A referenced part is not a fixed document.</summary>
    internal const string NotAFixedDocument = "PackagePart URI does not correspond to a FixedDocument.";

    /// <summary>The starting part does not hold a fixed document sequence.</summary>
    internal const string NotAFixedDocumentSequence = "PackagePart URI does not correspond to a FixedDocumentSequence.";

    /// <summary>A referenced part is not a fixed page.</summary>
    internal const string NotAFixedPage = "PackagePart URI does not correspond to a FixedPage.";

    /// <summary>A print ticket of a derived type was assigned.</summary>
    internal const string NotAPrintTicket = "Property is not a valid instance of PrintTicket.";

    /// <summary>The package cannot be read.</summary>
    internal const string NotOpenForReading = "Package is not open for reading.";

    /// <summary>A signature definition was read from the wrong reader position.</summary>
    internal const string NotSignatureDefinitionElement = "ReadXML method expects reader to have just parsed start element.";

    /// <summary>An obfuscated font is not named by a GUID.</summary>
    internal const string ObfuscatedFontNeedGuid = "Obfuscated font resources require valid GUID file name.";

    /// <summary>A writer operation was called on a package that cannot be written.</summary>
    internal const string OnlyWriters = "Only writers can call this method.";

    /// <summary>A part was opened for reading or writing twice.</summary>
    internal const string OpenDocOrElementAlreadyCalled = "OpenDocument or OpenElement already called.";

    /// <summary>The document has no URI to load content relative to.</summary>
    internal const string PackageUriNull = "XpsDocument URI is null. Use XpsDocument constructor that takes URI parameter.";

    /// <summary>A page was added while the previous page is still open.</summary>
    internal const string PanelOrSequenceAlreadyOpen = "Current DocumentSequence, FixedDocument, or FixedPage not completed.";

    /// <summary>A part of another package was used.</summary>
    internal const string PartFromDifferentContainer = "PackagePart belongs to a different container.";

    /// <summary>A referenced part does not exist.</summary>
    internal const string PartNotFound = "Package must contain an XPS PackagePart.";

    /// <summary>A print ticket was assigned after it was written.</summary>
    internal const string PrintTicketAlreadyCommitted = "PrintTicket was already committed.";

    /// <summary>The document uses markup compatibility and cannot be signed.</summary>
    internal const string SigningDoesNotMeetPolicy = "Document does not meet the signing policy.";

    /// <summary>A signature definition has no spot identifier.</summary>
    internal const string SpotIdRequiredAttribute = "SpotId is required for a valid XpsSignatureDefinition.";

    /// <summary>An image type other than JPEG, TIFF, HD Photo or PNG was requested.</summary>
    internal const string UnsupportedImageType = "XPS supports only JPG, TIF, WDP, and PNG image types.";

    /// <summary>A thumbnail type other than JPEG or PNG was requested.</summary>
    internal const string UnsupportedThumbnailImageType = "Thumbnails support only JPG and PNG image types.";

    /// <summary>The message for an empty or unusable content type.</summary>
    private static readonly CompositeFormat InvalidContentTypeFormat = CompositeFormat.Parse("'{0}' ContentType is not valid.");

    /// <summary>The message for an unknown attribute of a signature definition.</summary>
    private static readonly CompositeFormat InvalidAttributeFormat = CompositeFormat.Parse("'{0}' is not a valid attribute.");

    /// <summary>The message for an unknown element of a signature definition.</summary>
    private static readonly CompositeFormat InvalidElementFormat = CompositeFormat.Parse("'{0}' is not a valid element.");

    /// <summary>Words the failure for an empty or unusable content type.</summary>
    /// <param name="contentType">The content type.</param>
    /// <returns>The message.</returns>
    internal static string InvalidContentType(string contentType) => string.Format(CultureInfo.CurrentCulture, InvalidContentTypeFormat, contentType);

    /// <summary>Words the failure for an unknown attribute of a signature definition.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The message.</returns>
    internal static string NotValidSignatureDefinitionAttribute(string name) => string.Format(CultureInfo.CurrentCulture, InvalidAttributeFormat, name);

    /// <summary>Words the failure for an unknown element of a signature definition.</summary>
    /// <param name="name">The name of the element.</param>
    /// <returns>The message.</returns>
    internal static string NotValidSignatureDefinitionElement(string name) => string.Format(CultureInfo.CurrentCulture, InvalidElementFormat, name);
}
