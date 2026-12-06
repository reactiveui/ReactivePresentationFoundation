// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes a single frame as a baseline JPEG image.</summary>
public sealed class JpegBitmapEncoder : BitmapEncoder
{
    /// <summary>The default quality level.</summary>
    private const int DefaultQualityLevel = 75;

    /// <summary>The largest quality level.</summary>
    private const int MaximumQualityLevel = 100;

    /// <summary>The rotation and flip options.</summary>
    private readonly EncoderTransform _transform = new();

    /// <summary>The quality level.</summary>
    private int _qualityLevel = DefaultQualityLevel;

    /// <summary>Initializes a new instance of the <see cref="JpegBitmapEncoder"/> class.</summary>
    public JpegBitmapEncoder()
        : base(BitmapContainerFormat.Jpeg)
    {
    }

    /// <summary>Gets or sets a value indicating whether the image is flipped horizontally.</summary>
    public bool FlipHorizontal
    {
        get => _transform.FlipHorizontal;
        set => _transform.FlipHorizontal = value;
    }

    /// <summary>Gets or sets a value indicating whether the image is flipped vertically.</summary>
    public bool FlipVertical
    {
        get => _transform.FlipVertical;
        set => _transform.FlipVertical = value;
    }

    /// <summary>Gets or sets the quality level from 1 to 100.</summary>
    public int QualityLevel
    {
        get => _qualityLevel;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumQualityLevel);
            _qualityLevel = value;
        }
    }

    /// <summary>Gets or sets the lossless rotation.</summary>
    public Rotation Rotation
    {
        get => _transform.Rotation;
        set => _transform.Rotation = value;
    }

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames)
    {
        var frame = _transform.Apply(EncoderFrame.RequireSingle(frames));
        var jpeg = JpegEncoder.Encode(frame.Pixels, frame.Width, frame.Height, _qualityLevel, frame.DpiX, frame.DpiY, frame.Metadata);
        return FrameMetadataParts.From(frame.Metadata) is { IsEmpty: false } parts ? JpegMetadataWriter.Embed(jpeg, parts) : jpeg;
    }
}
