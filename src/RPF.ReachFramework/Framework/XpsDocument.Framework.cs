// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsDocument.cs.
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Markup;
using MS.Internal;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Adds the members that depend on PresentationFramework and System.Printing types.</summary>
public partial class XpsDocument
{
    /// <summary>Creates a writer that writes documents, pages and visuals into an XPS document.</summary>
    /// <param name="xpsDocument">The document, which is open for writing.</param>
    /// <returns>The writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(XpsDocument xpsDocument) => new(xpsDocument);

    /// <summary>Loads the fixed document sequence of the package for display or pagination.</summary>
    /// <returns>The fixed document sequence, or null when the package has none.</returns>
    /// <remarks>
    /// The documents and pages of the sequence load their content from the package on demand, through the URI of this
    /// document. A document opened by path is registered for that; a document created over a package needs the package
    /// added to <see cref="PackageStore"/> under the URI given to the constructor.
    /// </remarks>
    /// <exception cref="XpsPackagingException">The package cannot be read, the document has no URI, or the starting part is not a fixed document sequence.</exception>
    public FixedDocumentSequence GetFixedDocumentSequence()
    {
        CheckDisposed();
        if (!IsReader)
        {
            throw new XpsPackagingException(XpsMessages.NotOpenForReading);
        }

        if (Uri is null)
        {
            throw new XpsPackagingException(XpsMessages.PackageUriNull);
        }

        if (CurrentXpsManager.StartingPart is not { } start)
        {
            return null;
        }

        if (!XpsNames.SameContentType(start.ContentType, XpsNames.DocumentSequenceContentType))
        {
            throw new XpsPackagingException(XpsMessages.InvalidStartingPart);
        }

        var context = new ParserContext { BaseUri = PackUriHelper.Create(Uri, start.Uri) };
        var previous = XpsLoadingContext.ActivePackageUri;
        XpsLoadingContext.ActivePackageUri = PackUriHelper.GetPackageUri(context.BaseUri);
        try
        {
            using var stream = start.GetStream();
            return XamlReader.Load(stream, context, true) as FixedDocumentSequence ?? throw new XpsPackagingException(XpsMessages.NotAFixedDocumentSequence);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }
    }

    /// <summary>Loads the fixed document sequence of the package.</summary>
    /// <returns>The sequence, or null when the package has none.</returns>
    internal partial object LoadFixedDocumentSequence() => GetFixedDocumentSequence();
}
