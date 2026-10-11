// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes a PNG image.</summary>
public sealed class PngBitmapDecoder : BitmapDecoder
{
    /// <summary>Initializes a new instance of the <see cref="PngBitmapDecoder"/> class from a stream.</summary>
    /// <param name="bitmapStream">The encoded image stream, which remains open.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    public PngBitmapDecoder(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        : base(OpenContainer(bitmapStream, BitmapContainerFormat.Png, createOptions, cacheOption)) =>
        Initialize(createOptions, cacheOption);

    /// <summary>Initializes a new instance of the <see cref="PngBitmapDecoder"/> class from a file or package URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    public PngBitmapDecoder(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        : base(OpenContainer(bitmapUri, BitmapContainerFormat.Png, createOptions, cacheOption)) =>
        Initialize(createOptions, cacheOption);

    /// <summary>Initializes a new instance of the <see cref="PngBitmapDecoder"/> class over a validated container.</summary>
    /// <param name="container">The owned container.</param>
    internal PngBitmapDecoder(DecodedContainer container)
        : base(container)
    {
    }

    /// <inheritdoc/>
    internal override void SealObject()
    {
    }
}
