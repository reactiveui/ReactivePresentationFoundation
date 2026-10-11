// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i xps fixed page writer contract.</summary>
public interface IXpsFixedPageWriter : IStoryFragmentProvider
{
    /// <summary>Gets the link target stream.</summary>
    IList<string> LinkTargetStream { get; }

    /// <summary>Gets the page number.</summary>
    int PageNumber { get; }

    /// <summary>Sets the print ticket.</summary>
    PrintTicket PrintTicket { set; }

    /// <summary>Gets the uri.</summary>
    Uri Uri { get; }

    /// <summary>Gets the xml writer.</summary>
    XmlWriter XmlWriter { get; }

    /// <summary>Performs the add color context operation.</summary>
    /// <returns>The xps color context.</returns>
    XpsColorContext AddColorContext();

    /// <summary>Performs the add font operation.</summary>
    /// <returns>The xps font.</returns>
    XpsFont AddFont();

    /// <summary>Performs the add font operation.</summary>
    /// <param name="obfuscate">The obfuscate.</param>
    /// <returns>The xps font.</returns>
    XpsFont AddFont(bool obfuscate);

    /// <summary>Performs the add font operation.</summary>
    /// <param name="obfuscate">The obfuscate.</param>
    /// <param name="addRestrictedRelationship">The add restricted relationship.</param>
    /// <returns>The xps font.</returns>
    XpsFont AddFont(bool obfuscate, bool addRestrictedRelationship);

    /// <summary>Performs the add image operation.</summary>
    /// <param name="mimeType">The mime type.</param>
    /// <returns>The xps image.</returns>
    XpsImage AddImage(string mimeType);

    /// <summary>Performs the add image operation.</summary>
    /// <param name="imageType">The image type.</param>
    /// <returns>The xps image.</returns>
    XpsImage AddImage(XpsImageType imageType);

    /// <summary>Performs the add resource operation.</summary>
    /// <param name="resourceType">The resource type.</param>
    /// <param name="resourceUri">The resource uri.</param>
    /// <returns>The xps resource.</returns>
    XpsResource AddResource(Type resourceType, Uri resourceUri);

    /// <summary>Performs the add resource dictionary operation.</summary>
    /// <returns>The xps resource dictionary.</returns>
    XpsResourceDictionary AddResourceDictionary();

    /// <summary>Performs the add thumbnail operation.</summary>
    /// <param name="imageType">The image type.</param>
    /// <returns>The xps thumbnail.</returns>
    XpsThumbnail AddThumbnail(XpsImageType imageType);

    /// <summary>Performs the commit operation.</summary>
    void Commit();
}
