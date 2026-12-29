// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Encodes images in the Windows Media Photo (JPEG XR) format with a managed port of the jxrlib reference encoder.</summary>
public sealed class WmpBitmapEncoder : BitmapEncoder
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number 3.</summary>
    private const int Number3 = 3;

    /// <summary>The number 4.</summary>
    private const int Number4 = 4;

    /// <summary>The number 7.</summary>
    private const int Number7 = 7;

    /// <summary>The largest tile slice count.</summary>
    private const short MaximumTileSlices = 4096;

    /// <summary>The default image quality.</summary>
    private const float DefaultImageQualityLevel = 0.9F;

    /// <summary>The default overlap level.</summary>
    private const byte DefaultOverlapLevel = 1;

    /// <summary>The default alpha quality level.</summary>
    private const byte DefaultAlphaQualityLevel = 1;

    /// <summary>The default quality level.</summary>
    private const byte DefaultQualityLevel = 10;

    /// <summary>The default subsampling level.</summary>
    private const byte DefaultSubsamplingLevel = 3;

    /// <summary>The largest subsampling level.</summary>
    private const byte MaximumSubsamplingLevel = 3;

    /// <summary>The largest overlap level.</summary>
    private const byte MaximumOverlapLevel = 2;

    /// <summary>The largest image data discard level.</summary>
    private const byte MaximumImageDiscardLevel = 3;

    /// <summary>The largest alpha data discard level.</summary>
    private const byte MaximumAlphaDiscardLevel = 4;

    /// <summary>The rotation and flip options.</summary>
    private readonly EncoderTransform _transform = new();

    /// <summary>Initializes a new instance of the <see cref="WmpBitmapEncoder"/> class.</summary>
    public WmpBitmapEncoder()
        : base(BitmapContainerFormat.Wmp)
    {
    }

    /// <summary>Gets or sets the alpha data discard level from 0 to 4.</summary>
    public byte AlphaDataDiscardLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumAlphaDiscardLevel);
            field = value;
        }
    }

    /// <summary>Gets or sets the alpha quality level.</summary>
    public byte AlphaQualityLevel { get; set; } = DefaultAlphaQualityLevel;

    /// <summary>Gets or sets a value indicating whether compressed-domain operations are used.</summary>
    public bool CompressedDomainTranscode { get; set; } = true;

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

    /// <summary>Gets or sets a value indicating whether frequency order is used.</summary>
    public bool FrequencyOrder { get; set; } = true;

    /// <summary>Gets or sets the horizontal tile slice count from 0 to 4096.</summary>
    public short HorizontalTileSlices
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumTileSlices);
            field = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether overlap is ignored.</summary>
    public bool IgnoreOverlap { get; set; }

    /// <summary>Gets or sets the image data discard level from 0 to 3.</summary>
    public byte ImageDataDiscardLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumImageDiscardLevel);
            field = value;
        }
    }

    /// <summary>Gets or sets the image quality level from 0 to 1.</summary>
    public float ImageQualityLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1F);
            field = value;
        }
    } = DefaultImageQualityLevel;

    /// <summary>Gets or sets a value indicating whether alpha is interleaved.</summary>
    public bool InterleavedAlpha { get; set; }

    /// <summary>Gets or sets a value indicating whether encoding is lossless.</summary>
    public bool Lossless { get; set; }

    /// <summary>Gets or sets the overlap level from 0 to 2.</summary>
    public byte OverlapLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumOverlapLevel);
            field = value;
        }
    } = DefaultOverlapLevel;

    /// <summary>Gets or sets the quality level from 1 to 255.</summary>
    public byte QualityLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfZero(value);
            field = value;
        }
    } = DefaultQualityLevel;

    /// <summary>Gets or sets the lossless rotation.</summary>
    public Rotation Rotation
    {
        get => _transform.Rotation;
        set => _transform.Rotation = value;
    }

    /// <summary>Gets or sets the subsampling level from 0 to 3.</summary>
    public byte SubsamplingLevel
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumSubsamplingLevel);
            field = value;
        }
    } = DefaultSubsamplingLevel;

    /// <summary>Gets or sets a value indicating whether the codec options are used.</summary>
    public bool UseCodecOptions { get; set; }

    /// <summary>Gets or sets the vertical tile slice count from 0 to 4096.</summary>
    public short VerticalTileSlices
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumTileSlices);
            field = value;
        }
    }

    /// <inheritdoc/>
    internal override EncoderFrame CreateEncoderFrame(BitmapSource frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return EncoderFrame.FromNative(frame, EncodedFormat(frame.Format));
    }

    /// <inheritdoc/>
    internal override byte[] Encode(IReadOnlyList<EncoderFrame> frames)
    {
        var frame = EncoderFrame.RequireSingle(frames);
        var options = new JpegXrEncoderOptions
        {
            Frame = frame,
            UseWpfQuality = true,
            ImageQualityLevel = ImageQualityLevel,
            Lossless = Lossless,
            Orientation = Orientation(),
            UseCodecOptions = UseCodecOptions,
            QualityLevel = QualityLevel,
            SubsamplingLevel = SubsamplingLevel,
            OverlapLevel = OverlapLevel,
            HorizontalTileSlices = HorizontalTileSlices,
            VerticalTileSlices = VerticalTileSlices,
            FrequencyOrder = FrequencyOrder,
            InterleavedAlpha = InterleavedAlpha,
            AlphaQualityLevel = AlphaQualityLevel,
            ImageDataDiscardLevel = ImageDataDiscardLevel,
            AlphaDataDiscardLevel = AlphaDataDiscardLevel,
            DpiX = frame.DpiX,
            DpiY = frame.DpiY,
        };
        return JpegXrEncoder.Encode(frame.NativePixels ?? [], frame.NativeStride, (frame.Width, frame.Height), FormatIndex(frame.NativeFormat), options);
    }

    /// <summary>Returns the pixel format the encoder stores for a source format.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>The stored format.</returns>
    private static PixelFormat EncodedFormat(PixelFormat format) => format.Id switch
    {
        PixelFormatId.Gray2 or PixelFormatId.Gray4 => PixelFormats.Gray8,
        PixelFormatId.Default or PixelFormatId.Indexed1 or PixelFormatId.Indexed2 or PixelFormatId.Indexed4 or PixelFormatId.Indexed8 => PixelFormats.Bgra32,
        _ => format,
    };

    /// <summary>Returns the last byte of the WIC GUID of a stored pixel format.</summary>
    /// <param name="format">The stored format.</param>
    /// <returns>The GUID byte.</returns>
    /// <remarks>The identifiers of the pixel formats are the last bytes of their WIC GUIDs.</remarks>
    private static int FormatIndex(PixelFormat format) => (int)format.Id;

    /// <summary>Returns the codestream orientation of the rotation and flips.</summary>
    /// <returns>The orientation, from 0 to 7.</returns>
    private int Orientation()
    {
        var orientation = Rotation switch
        {
            Rotation.Rotate90 => Number4,
            Rotation.Rotate180 => Number3,
            Rotation.Rotate270 => Number7,
            _ => 0,
        };
        if (FlipHorizontal)
        {
            orientation ^= Number2;
        }

        if (FlipVertical)
        {
            orientation ^= 1;
        }

        return orientation;
    }
}
