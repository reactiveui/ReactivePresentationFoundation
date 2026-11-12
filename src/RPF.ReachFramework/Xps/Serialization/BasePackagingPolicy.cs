// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the base packaging policy.</summary>
[SuppressMessage("Design", "SST2300", Justification = "WPF declares Dispose() without a Dispose(bool) overload on this type.")]
public abstract class BasePackagingPolicy : IDisposable
{
    /// <summary>Gets the current fixed document uri.</summary>
    public abstract Uri CurrentFixedDocumentUri { get; }

    /// <summary>Gets the current fixed page uri.</summary>
    public abstract Uri CurrentFixedPageUri { get; }

    /// <summary>Performs the acquire resource stream for xps color context operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsColorContext(string resourceId);

    /// <summary>Performs the acquire resource stream for xps font operation.</summary>
    /// <returns>The xps resource stream.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsFont();

    /// <summary>Performs the acquire resource stream for xps font operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsFont(string resourceId);

    /// <summary>Performs the acquire resource stream for xps image operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsImage(string resourceId);

    /// <summary>Performs the acquire resource stream for xps resource dictionary operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    /// <returns>The xps resource stream.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsResourceDictionary(string resourceId);

    /// <summary>Performs the acquire stream for link targets operation.</summary>
    /// <returns>The i list.</returns>
    public abstract IList<string> AcquireStreamForLinkTargets();

    /// <summary>Performs the acquire xml writer for fixed document operation.</summary>
    /// <returns>The xml writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedDocument();

    /// <summary>Performs the acquire xml writer for fixed document sequence operation.</summary>
    /// <returns>The xml writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedDocumentSequence();

    /// <summary>Performs the acquire xml writer for fixed page operation.</summary>
    /// <returns>The xml writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedPage();

    /// <summary>Performs the acquire xml writer for page operation.</summary>
    /// <returns>The xml writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForPage();

    /// <summary>Performs the acquire xml writer for resource dictionary operation.</summary>
    /// <returns>The xml writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForResourceDictionary();

    /// <summary>Performs the persist print ticket operation.</summary>
    /// <param name="printTicket">The print ticket.</param>
    public abstract void PersistPrintTicket(PrintTicket printTicket);

    /// <summary>Performs the pre commit current page operation.</summary>
    public abstract void PreCommitCurrentPage();

    /// <summary>Performs the relate resource to current page operation.</summary>
    /// <param name="targetUri">The target uri.</param>
    /// <param name="relationshipName">The relationship name.</param>
    public abstract void RelateResourceToCurrentPage(Uri targetUri, string relationshipName);

    /// <summary>Performs the relate restricted font to current document operation.</summary>
    /// <param name="targetUri">The target uri.</param>
    public abstract void RelateRestrictedFontToCurrentDocument(Uri targetUri);

    /// <summary>Performs the release resource stream for xps color context operation.</summary>
    public abstract void ReleaseResourceStreamForXpsColorContext();

    /// <summary>Performs the release resource stream for xps font operation.</summary>
    public abstract void ReleaseResourceStreamForXpsFont();

    /// <summary>Performs the release resource stream for xps font operation.</summary>
    /// <param name="resourceId">The resource id.</param>
    public abstract void ReleaseResourceStreamForXpsFont(string resourceId);

    /// <summary>Performs the release resource stream for xps image operation.</summary>
    public abstract void ReleaseResourceStreamForXpsImage();

    /// <summary>Performs the release resource stream for xps resource dictionary operation.</summary>
    public abstract void ReleaseResourceStreamForXpsResourceDictionary();

    /// <summary>Performs the release xml writer for fixed document operation.</summary>
    public abstract void ReleaseXmlWriterForFixedDocument();

    /// <summary>Performs the release xml writer for fixed document sequence operation.</summary>
    public abstract void ReleaseXmlWriterForFixedDocumentSequence();

    /// <summary>Performs the release xml writer for fixed page operation.</summary>
    public abstract void ReleaseXmlWriterForFixedPage();

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
