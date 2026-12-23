// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Describes a built-in bitmap codec.</summary>
internal sealed class BuiltInBitmapCodecInfo : BitmapCodecInfo
{
    /// <summary>The format being described.</summary>
    private readonly BitmapContainerFormat _format;

    /// <summary>Whether the codec encodes rather than decodes.</summary>
    private readonly bool _isEncoder;

    /// <summary>Initializes a new instance of the <see cref="BuiltInBitmapCodecInfo"/> class.</summary>
    /// <param name="format">The container format.</param>
    /// <param name="isEncoder">Whether the codec is an encoder.</param>
    internal BuiltInBitmapCodecInfo(BitmapContainerFormat format, bool isEncoder)
    {
        _format = format;
        _isEncoder = isEncoder;
    }

    /// <inheritdoc/>
    public override string Author => _isEncoder ? "Microsoft Corporation" : "Microsoft";

    /// <inheritdoc/>
    public override Guid ContainerFormat => BitmapContainers.GetGuid(_format);

    /// <inheritdoc/>
    public override string DeviceManufacturer => string.Empty;

    /// <inheritdoc/>
    public override string DeviceModels => string.Empty;

    /// <inheritdoc/>
    public override string FileExtensions => _format switch
    {
        BitmapContainerFormat.Png => ".png",
        BitmapContainerFormat.Bmp => ".bmp,.dib,.rle",
        BitmapContainerFormat.Gif => ".gif",
        BitmapContainerFormat.Jpeg => _isEncoder ? ".jpg,.jpeg,.jpe,.jfif,.exif" : ".jpeg,.jpe,.jpg,.jfif,.exif",
        BitmapContainerFormat.Tiff => ".tiff,.tif",
        BitmapContainerFormat.Icon => ".ico,.icon",
        _ => ".wdp,.jxr",
    };

    /// <inheritdoc/>
    public override string FriendlyName => $"{FormatName} {(_isEncoder ? "Encoder" : "Decoder")}";

    /// <inheritdoc/>
    public override string MimeTypes => _format switch
    {
        BitmapContainerFormat.Png => "image/png",
        BitmapContainerFormat.Bmp => "image/bmp",
        BitmapContainerFormat.Gif => "image/gif",
        BitmapContainerFormat.Jpeg => "image/jpeg,image/jpe,image/jpg",
        BitmapContainerFormat.Tiff => "image/tiff,image/tif",
        BitmapContainerFormat.Icon => _isEncoder ? "image/ico" : "image/ico,image/x-icon",
        _ => "image/vnd.ms-photo",
    };

    /// <inheritdoc/>
    public override Version SpecificationVersion => new(1, 0, 0, 0);

    /// <inheritdoc/>
    public override bool SupportsAnimation => _format == BitmapContainerFormat.Gif;

    /// <inheritdoc/>
    public override bool SupportsLossless => _format != BitmapContainerFormat.Jpeg;

    /// <inheritdoc/>
    public override bool SupportsMultipleFrames => _format is BitmapContainerFormat.Gif or BitmapContainerFormat.Tiff or BitmapContainerFormat.Icon or BitmapContainerFormat.Wmp;

    /// <inheritdoc/>
    public override Version Version => new(1, 0, 0, 0);

    /// <summary>Gets the display name of the format.</summary>
    private string FormatName => _format switch
    {
        BitmapContainerFormat.Png => "PNG",
        BitmapContainerFormat.Bmp => "BMP",
        BitmapContainerFormat.Gif => "GIF",
        BitmapContainerFormat.Jpeg => "JPEG",
        BitmapContainerFormat.Tiff => "TIFF",
        BitmapContainerFormat.Icon => "ICO",
        _ => "WMPhoto",
    };
}
