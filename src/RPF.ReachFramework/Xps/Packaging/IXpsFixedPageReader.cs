// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i xps fixed page reader contract.</summary>
public interface IXpsFixedPageReader : IStoryFragmentProvider
{
    /// <summary>Gets the color contexts.</summary>
    ICollection<XpsColorContext> ColorContexts { get; }

    /// <summary>Gets the fonts.</summary>
    ICollection<XpsFont> Fonts { get; }

    /// <summary>Gets the images.</summary>
    ICollection<XpsImage> Images { get; }

    /// <summary>Gets the page number.</summary>
    int PageNumber { get; }

    /// <summary>Gets the print ticket.</summary>
    PrintTicket PrintTicket { get; }

    /// <summary>Gets the resource dictionaries.</summary>
    ICollection<XpsResourceDictionary> ResourceDictionaries { get; }

    /// <summary>Gets the story fragment.</summary>
    XpsStructure StoryFragment { get; }

    /// <summary>Gets the thumbnail.</summary>
    XpsThumbnail Thumbnail { get; }

    /// <summary>Gets the uri.</summary>
    Uri Uri { get; }

    /// <summary>Gets the xml reader.</summary>
    XmlReader XmlReader { get; }

    /// <summary>Gets the color context.</summary>
    /// <param name="uri">The uri.</param>
    /// <returns>The xps color context.</returns>
    XpsColorContext GetColorContext(Uri uri);

    /// <summary>Gets the font.</summary>
    /// <param name="uri">The uri.</param>
    /// <returns>The xps font.</returns>
    XpsFont GetFont(Uri uri);

    /// <summary>Gets the image.</summary>
    /// <param name="uri">The uri.</param>
    /// <returns>The xps image.</returns>
    XpsImage GetImage(Uri uri);

    /// <summary>Gets the resource.</summary>
    /// <param name="resourceUri">The resource uri.</param>
    /// <returns>The xps resource.</returns>
    XpsResource GetResource(Uri resourceUri);

    /// <summary>Gets the resource dictionary.</summary>
    /// <param name="uri">The uri.</param>
    /// <returns>The xps resource dictionary.</returns>
    XpsResourceDictionary GetResourceDictionary(Uri uri);
}
