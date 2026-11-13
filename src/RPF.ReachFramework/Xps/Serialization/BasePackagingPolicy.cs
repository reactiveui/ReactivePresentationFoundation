// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsPackagingPolicy.cs.
using System.Diagnostics.CodeAnalysis;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Describes where a serializer writes the parts of a document. A serializer acquires the writer or stream of a part, writes to it and
/// releases it; a policy decides what an acquired part is and when it is committed.
/// </summary>
[SuppressMessage("Design", "SST2300", Justification = "WPF declares Dispose() without a Dispose(bool) overload on this type.")]
public abstract class BasePackagingPolicy : IDisposable
{
    /// <summary>Gets the part name of the document that is being written.</summary>
    public abstract Uri CurrentFixedDocumentUri { get; }

    /// <summary>Gets the part name of the page that is being written.</summary>
    public abstract Uri CurrentFixedPageUri { get; }

    /// <summary>Acquires the stream of a color profile of the current page.</summary>
    /// <param name="resourceId">The identifier of the profile.</param>
    /// <returns>The stream and part name of the profile.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsColorContext(string resourceId);

    /// <summary>Acquires the stream of the one font of the current page.</summary>
    /// <returns>The stream and part name of the font.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsFont();

    /// <summary>Acquires the stream of a named font of the current page.</summary>
    /// <param name="resourceId">The name that identifies the font.</param>
    /// <returns>The stream and part name of the font.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsFont(string resourceId);

    /// <summary>Acquires the stream of an image of the current page.</summary>
    /// <param name="resourceId">The content type of the image.</param>
    /// <returns>The stream and part name of the image.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsImage(string resourceId);

    /// <summary>Acquires the stream of a resource dictionary part of the current page.</summary>
    /// <param name="resourceId">The identifier of the dictionary.</param>
    /// <returns>The stream and part name of the dictionary.</returns>
    public abstract XpsResourceStream AcquireResourceStreamForXpsResourceDictionary(string resourceId);

    /// <summary>Gets the list that collects the names of the link targets on the current page.</summary>
    /// <returns>The list of names.</returns>
    public abstract IList<string> AcquireStreamForLinkTargets();

    /// <summary>Acquires the writer of the markup of a document.</summary>
    /// <returns>The writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedDocument();

    /// <summary>Acquires the writer of the markup of a document sequence.</summary>
    /// <returns>The writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedDocumentSequence();

    /// <summary>Acquires the writer of the markup of a page.</summary>
    /// <returns>The writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForFixedPage();

    /// <summary>Gets the writer that collects the content of the current page.</summary>
    /// <returns>The writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForPage();

    /// <summary>Gets the writer that collects the resource dictionary entries of the current page.</summary>
    /// <returns>The writer.</returns>
    public abstract XmlWriter AcquireXmlWriterForResourceDictionary();

    /// <summary>Sets the print ticket of the part that is being written.</summary>
    /// <param name="printTicket">The print ticket.</param>
    public abstract void PersistPrintTicket(PrintTicket printTicket);

    /// <summary>Writes the collected resources and content of the current page into its markup.</summary>
    public abstract void PreCommitCurrentPage();

    /// <summary>Relates the current page to a part it uses.</summary>
    /// <param name="targetUri">The name of the part.</param>
    /// <param name="relationshipName">The relationship type.</param>
    public abstract void RelateResourceToCurrentPage(Uri targetUri, string relationshipName);

    /// <summary>Marks a font as restricted for the current document.</summary>
    /// <param name="targetUri">The name of the font part.</param>
    public abstract void RelateRestrictedFontToCurrentDocument(Uri targetUri);

    /// <summary>Releases the stream of the color profile.</summary>
    public abstract void ReleaseResourceStreamForXpsColorContext();

    /// <summary>Releases the stream of the one font of the current page.</summary>
    public abstract void ReleaseResourceStreamForXpsFont();

    /// <summary>Releases the stream of a named font.</summary>
    /// <param name="resourceId">The name that identifies the font.</param>
    public abstract void ReleaseResourceStreamForXpsFont(string resourceId);

    /// <summary>Releases the stream of the image.</summary>
    public abstract void ReleaseResourceStreamForXpsImage();

    /// <summary>Releases the stream of the resource dictionary part.</summary>
    public abstract void ReleaseResourceStreamForXpsResourceDictionary();

    /// <summary>Releases the writer of the document markup.</summary>
    public abstract void ReleaseXmlWriterForFixedDocument();

    /// <summary>Releases the writer of the sequence markup.</summary>
    public abstract void ReleaseXmlWriterForFixedDocumentSequence();

    /// <summary>Releases the writer of the page markup.</summary>
    public abstract void ReleaseXmlWriterForFixedPage();

    /// <inheritdoc/>
    void IDisposable.Dispose() => GC.SuppressFinalize(this);
}
