// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes a Windows Media Photo image.</summary>
public sealed class WmpBitmapDecoder : BitmapDecoder
{
    /// <summary>Initializes a new instance of the <see cref="WmpBitmapDecoder"/> class from a stream.</summary>
    /// <param name="bitmapStream">The encoded image stream, which remains open.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    public WmpBitmapDecoder(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        : base(OpenContainer(bitmapStream, BitmapContainerFormat.Wmp, createOptions, cacheOption)) =>
        Initialize(createOptions, cacheOption);

    /// <summary>Initializes a new instance of the <see cref="WmpBitmapDecoder"/> class from a file or package URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    public WmpBitmapDecoder(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        : base(OpenContainer(bitmapUri, BitmapContainerFormat.Wmp, createOptions, cacheOption)) =>
        Initialize(createOptions, cacheOption);

    /// <summary>Initializes a new instance of the <see cref="WmpBitmapDecoder"/> class over a validated container.</summary>
    /// <param name="container">The owned container.</param>
    internal WmpBitmapDecoder(DecodedContainer container)
        : base(container)
    {
    }

    /// <inheritdoc/>
    internal override void SealObject()
    {
    }
}
