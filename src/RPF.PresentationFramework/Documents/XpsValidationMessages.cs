// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PresentationFramework/Resources/Strings.resx.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows.Documents;

/// <summary>Supplies the pinned neutral WPF diagnostics for the composed XPS XML foundations.</summary>
internal static class XpsValidationMessages
{
    /// <summary>The unsupported part or resource content-type diagnostic.</summary>
    internal const string UnsupportedMimeType = "Stream content type is not a supported XPS content type.";

    /// <summary>The unsupported root namespace diagnostic.</summary>
    internal const string UnsupportedRootNamespace = "Unexpected XML namespace of root element tag.";

    /// <summary>The duplicate-reference diagnostic.</summary>
    internal const string DuplicateReference = "Element that cannot be shared was referenced more than once.";

    /// <summary>The undeclared-resource diagnostic.</summary>
    internal const string UnlistedResource = "XPS FixedPage markup references a resource that is not listed using a required-resource relationship or has an incorrect content type.";

    /// <summary>The unsupported source encoding diagnostic.</summary>
    internal const string UnsupportedEncoding = "XPS markup must be in one of the following XML encodings: UTF-8, UTF-16.";

    /// <summary>The duplicate print-ticket relationship diagnostic.</summary>
    internal const string MultiplePrintTickets = "PackagePart has more than one Print Ticket relationship.";

    /// <summary>The invalid print-ticket target diagnostic.</summary>
    internal const string IncorrectPrintTicket = "PackagePart references a Print Ticket that has an incorrect content type.";

    /// <summary>The duplicate part-thumbnail relationship diagnostic.</summary>
    internal const string MultiplePartThumbnails = "PackagePart has more than one Thumbnail relationship.";

    /// <summary>The duplicate package-thumbnail relationship diagnostic.</summary>
    internal const string MultiplePackageThumbnails = "Package has more than one Thumbnail relationship.";

    /// <summary>The invalid thumbnail target diagnostic.</summary>
    internal const string IncorrectThumbnail = "PackagePart references a Thumbnail that has an incorrect content type.";

    /// <summary>The invalid restricted-font target diagnostic.</summary>
    internal const string IncorrectRestrictedFont = "PackagePart references a Restricted Font that has an incorrect content type.";

    /// <summary>The duplicate package discard-control relationship diagnostic.</summary>
    internal const string MultipleDiscardControls = "Package has more than one Discard Control relationship.";

    /// <summary>The invalid discard-control target diagnostic.</summary>
    internal const string IncorrectDiscardControl = "PackagePart references a Discard Control that has an incorrect content type.";

    /// <summary>The package-boundary violation diagnostic.</summary>
    internal const string OutsidePackage = "URI in the XPS document points outside the Package.";

    /// <summary>The PageContent root-type diagnostic.</summary>
    internal const string UnsupportedPageType = "PageContent can reference only FixedPage stream. The current stream is type '{0}'.";

    /// <summary>The PageContent unsupported stream content-type diagnostic.</summary>
    internal const string UnsupportedPageMimeType = "PageContent.Source references an unrecognized type of page stream.";

    /// <summary>The DocumentStructure content-type diagnostic.</summary>
    internal const string InvalidDocumentStructureContentType = "Invalid content type for DocumentStructure part.";

    /// <summary>The StoryFragments content-type diagnostic.</summary>
    internal const string InvalidStoryFragmentsContentType = "Invalid content type for StoryFragments part.";

    /// <summary>The StoryFragments root-type diagnostic.</summary>
    internal const string InvalidStoryFragmentsMarkup = "StoryFragments part failed to load.";
}
