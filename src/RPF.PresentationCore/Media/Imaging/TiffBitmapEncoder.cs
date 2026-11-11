// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes one or more frames as a TIFF image.</summary>
public sealed class TiffBitmapEncoder : BitmapEncoder
{
    /// <summary>Initializes a new instance of the <see cref="TiffBitmapEncoder"/> class.</summary>
    public TiffBitmapEncoder()
        : base(BitmapContainerFormat.Tiff)
    {
    }

    /// <summary>Gets or sets the requested compression; the encoder always writes uncompressed data.</summary>
    public TiffCompressOption Compression { get; set; } = TiffCompressOption.Default;

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames) => TiffWriter.Encode(frames);
}
