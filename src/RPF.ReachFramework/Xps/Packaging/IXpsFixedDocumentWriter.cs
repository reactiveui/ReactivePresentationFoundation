// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i xps fixed document writer contract.</summary>
public interface IXpsFixedDocumentWriter : IDocumentStructureProvider
{
    /// <summary>Gets the document number.</summary>
    int DocumentNumber { get; }

    /// <summary>Sets the print ticket.</summary>
    PrintTicket PrintTicket { set; }

    /// <summary>Gets the uri.</summary>
    Uri Uri { get; }

    /// <summary>Performs the add fixed page operation.</summary>
    /// <returns>The i xps fixed page writer.</returns>
    IXpsFixedPageWriter AddFixedPage();

    /// <summary>Performs the add thumbnail operation.</summary>
    /// <param name="imageType">The image type.</param>
    /// <returns>The xps thumbnail.</returns>
    XpsThumbnail AddThumbnail(XpsImageType imageType);

    /// <summary>Performs the commit operation.</summary>
    void Commit();
}
