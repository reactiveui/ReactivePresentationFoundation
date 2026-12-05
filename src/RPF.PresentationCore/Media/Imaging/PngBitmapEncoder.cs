// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes a single frame as a PNG image; an indexed frame is written with its palette, other frames as truecolor.</summary>
public sealed class PngBitmapEncoder : BitmapEncoder
{
    /// <summary>Initializes a new instance of the <see cref="PngBitmapEncoder"/> class.</summary>
    public PngBitmapEncoder()
        : base(BitmapContainerFormat.Png)
    {
    }

    /// <summary>Gets or sets the interlace option; the encoder always writes non-interlaced images.</summary>
    public PngInterlaceOption Interlace { get; set; } = PngInterlaceOption.Default;

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames)
    {
        var frame = EncoderFrame.RequireSingle(frames);
        var png = frame.Indices is null ? BgraPngEncoder.Encode(frame.Pixels, frame.Width, frame.Height, frame.DpiX, frame.DpiY) : IndexedPngEncoder.Encode(frame);
        return FrameMetadataParts.From(frame.Metadata) is { IsEmpty: false } parts ? PngMetadataWriter.Embed(png, parts) : png;
    }
}
