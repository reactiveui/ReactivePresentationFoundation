// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Windows.Xps.Packaging;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the xps packaging policy.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
public class XpsPackagingPolicy : BasePackagingPolicy
{
    /// <summary>Stores the subscribers of the packaging progress event.</summary>
    private PackagingProgressEventHandler _packagingProgressEvent;

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingPolicy"/> class.</summary>
    /// <param name="xpsPackage">The xps package.</param>
    public XpsPackagingPolicy(XpsDocument xpsPackage)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingPolicy"/> class.</summary>
    /// <param name="xpsPackage">The xps package.</param>
    /// <param name="interleavingType">The interleaving type.</param>
    public XpsPackagingPolicy(XpsDocument xpsPackage, PackageInterleavingOrder interleavingType)
    {
    }

    /// <summary>Occurs when the packaging progress event is raised.</summary>
    public event PackagingProgressEventHandler PackagingProgressEvent
    {
        add => _packagingProgressEvent += value;
        remove => _packagingProgressEvent -= value;
    }

    /// <summary>Gets the current fixed document uri.</summary>
    public override Uri CurrentFixedDocumentUri { get; }

    /// <summary>Gets the current fixed page uri.</summary>
    public override Uri CurrentFixedPageUri { get; }

    /// <summary>Performs the acquire resource stream for xps color context operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public override XpsResourceStream AcquireResourceStreamForXpsColorContext(string resourceId) =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireResourceStreamForXpsColorContext is not implemented by RPF yet.");

    /// <summary>Performs the acquire resource stream for xps font operation.</summary>
    /// <returns>The xps resource stream.</returns>
    public override XpsResourceStream AcquireResourceStreamForXpsFont() =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireResourceStreamForXpsFont() is not implemented by RPF yet.");

    /// <summary>Performs the acquire resource stream for xps font operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public override XpsResourceStream AcquireResourceStreamForXpsFont(string resourceId) =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireResourceStreamForXpsFont(String) is not implemented by RPF yet.");

    /// <summary>Performs the acquire resource stream for xps image operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public override XpsResourceStream AcquireResourceStreamForXpsImage(string resourceId) =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireResourceStreamForXpsImage is not implemented by RPF yet.");

    /// <summary>Performs the acquire resource stream for xps resource dictionary operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public override XpsResourceStream AcquireResourceStreamForXpsResourceDictionary(string resourceId) =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireResourceStreamForXpsResourceDictionary is not implemented by RPF yet.");

    /// <summary>Performs the acquire stream for link targets operation.</summary>
    /// <returns>The i list.</returns>
    public override IList<string> AcquireStreamForLinkTargets() => throw new NotSupportedException("XpsPackagingPolicy.AcquireStreamForLinkTargets is not implemented by RPF yet.");

    /// <summary>Performs the acquire xml writer for fixed document operation.</summary>
    /// <returns>The xml writer.</returns>
    public override XmlWriter AcquireXmlWriterForFixedDocument() =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireXmlWriterForFixedDocument is not implemented by RPF yet.");

    /// <summary>Performs the acquire xml writer for fixed document sequence operation.</summary>
    /// <returns>The xml writer.</returns>
    public override XmlWriter AcquireXmlWriterForFixedDocumentSequence() =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireXmlWriterForFixedDocumentSequence is not implemented by RPF yet.");

    /// <summary>Performs the acquire xml writer for fixed page operation.</summary>
    /// <returns>The xml writer.</returns>
    public override XmlWriter AcquireXmlWriterForFixedPage() => throw new NotSupportedException("XpsPackagingPolicy.AcquireXmlWriterForFixedPage is not implemented by RPF yet.");

    /// <summary>Performs the acquire xml writer for page operation.</summary>
    /// <returns>The xml writer.</returns>
    public override XmlWriter AcquireXmlWriterForPage() => throw new NotSupportedException("XpsPackagingPolicy.AcquireXmlWriterForPage is not implemented by RPF yet.");

    /// <summary>Performs the acquire xml writer for resource dictionary operation.</summary>
    /// <returns>The xml writer.</returns>
    public override XmlWriter AcquireXmlWriterForResourceDictionary() =>
        throw new NotSupportedException("XpsPackagingPolicy.AcquireXmlWriterForResourceDictionary is not implemented by RPF yet.");

    /// <summary>Performs the persist print ticket operation.</summary>
    /// <param name="printTicket">The print ticket.</param>
    public override void PersistPrintTicket(PrintTicket printTicket) => throw new NotSupportedException("XpsPackagingPolicy.PersistPrintTicket is not implemented by RPF yet.");

    /// <summary>Performs the pre commit current page operation.</summary>
    public override void PreCommitCurrentPage() => throw new NotSupportedException("XpsPackagingPolicy.PreCommitCurrentPage is not implemented by RPF yet.");

    /// <summary>Performs the relate resource to current page operation.</summary>
    /// <param name="targetUri">The target uri.</param>
    /// <param name="relationshipName">The relationship name.</param>
    public override void RelateResourceToCurrentPage(Uri targetUri, string relationshipName) =>
        throw new NotSupportedException("XpsPackagingPolicy.RelateResourceToCurrentPage is not implemented by RPF yet.");

    /// <summary>Performs the relate restricted font to current document operation.</summary>
    /// <param name="targetUri">The target uri.</param>
    public override void RelateRestrictedFontToCurrentDocument(Uri targetUri) =>
        throw new NotSupportedException("XpsPackagingPolicy.RelateRestrictedFontToCurrentDocument is not implemented by RPF yet.");

    /// <summary>Performs the release resource stream for xps color context operation.</summary>
    public override void ReleaseResourceStreamForXpsColorContext() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseResourceStreamForXpsColorContext is not implemented by RPF yet.");

    /// <summary>Performs the release resource stream for xps font operation.</summary>
    public override void ReleaseResourceStreamForXpsFont() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseResourceStreamForXpsFont() is not implemented by RPF yet.");

    /// <summary>Performs the release resource stream for xps font operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    public override void ReleaseResourceStreamForXpsFont(string resourceId) =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseResourceStreamForXpsFont(String) is not implemented by RPF yet.");

    /// <summary>Performs the release resource stream for xps image operation.</summary>
    public override void ReleaseResourceStreamForXpsImage() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseResourceStreamForXpsImage is not implemented by RPF yet.");

    /// <summary>Performs the release resource stream for xps resource dictionary operation.</summary>
    public override void ReleaseResourceStreamForXpsResourceDictionary() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseResourceStreamForXpsResourceDictionary is not implemented by RPF yet.");

    /// <summary>Performs the release xml writer for fixed document operation.</summary>
    public override void ReleaseXmlWriterForFixedDocument() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseXmlWriterForFixedDocument is not implemented by RPF yet.");

    /// <summary>Performs the release xml writer for fixed document sequence operation.</summary>
    public override void ReleaseXmlWriterForFixedDocumentSequence() =>
        throw new NotSupportedException("XpsPackagingPolicy.ReleaseXmlWriterForFixedDocumentSequence is not implemented by RPF yet.");

    /// <summary>Performs the release xml writer for fixed page operation.</summary>
    public override void ReleaseXmlWriterForFixedPage() => throw new NotSupportedException("XpsPackagingPolicy.ReleaseXmlWriterForFixedPage is not implemented by RPF yet.");
}
