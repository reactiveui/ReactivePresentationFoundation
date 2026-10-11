// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes one or more frames as a GIF image.</summary>
public sealed class GifBitmapEncoder : BitmapEncoder
{
    /// <summary>Initializes a new instance of the <see cref="GifBitmapEncoder"/> class.</summary>
    public GifBitmapEncoder()
        : base(BitmapContainerFormat.Gif)
    {
    }

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames) => GifWriter.Encode(frames, FrameMetadataParts.From(ContainerMetadata)?.Root);
}
