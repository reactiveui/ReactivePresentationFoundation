// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

/// <summary>Writes the bitmaps a document uses as image parts. A bitmap is written once for a document and related to each page that uses it.</summary>
/// <param name="policy">The packaging policy the parts are written through.</param>
internal sealed class XpsImageWriter(BasePackagingPolicy policy)
{
    /// <summary>The part names of the bitmaps written for the current document.</summary>
    private readonly Dictionary<BitmapSource, Uri> _documentImages = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The image parts the current page is related to.</summary>
    private readonly HashSet<Uri> _pageImages = [];

    /// <summary>Forgets the bitmaps of the previous document.</summary>
    internal void BeginDocument() => _documentImages.Clear();

    /// <summary>Forgets the image parts of the previous page.</summary>
    internal void BeginPage() => _pageImages.Clear();

    /// <summary>Gets the part name of a bitmap, writing the bitmap as a PNG image when the document does not hold it yet.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The part name of the image.</returns>
    internal Uri GetUri(BitmapSource bitmap)
    {
        ref var uri = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_documentImages, bitmap, out _);
        uri ??= Write(bitmap);
        if (_pageImages.Add(uri))
        {
            policy.RelateResourceToCurrentPage(uri, XpsNames.ResourceRelationship);
        }

        return uri;
    }

    /// <summary>Writes a bitmap as a PNG image part of the current page.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The part name of the image.</returns>
    private Uri Write(BitmapSource bitmap)
    {
        var resource = policy.AcquireResourceStreamForXpsImage(XpsNames.PngContentType);
        var uri = resource.Uri;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(bitmap as BitmapFrame ?? BitmapFrame.Create(bitmap));
        encoder.Save(resource.Stream);
        policy.ReleaseResourceStreamForXpsImage();
        return uri;
    }
}
