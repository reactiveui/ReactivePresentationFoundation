// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Supplies the image decoder registered by the rendering host.</summary>
public static class ImageServices
{
    /// <summary>Stores initialization state or image data.</summary>
    private static IImageDecoder? _decoder;

    /// <summary>The optional encoder registered by the rendering host.</summary>
    private static IPngImageEncoder? _pngEncoder;

    /// <summary>The optional visual rasterizer registered by the rendering host.</summary>
    private static IVisualRasterizer? _visualRasterizer;

    /// <summary>Gets or sets the optional host visual rasterizer.</summary>
    public static IVisualRasterizer? VisualRasterizer
    {
        get => Volatile.Read(ref _visualRasterizer);
        set => Volatile.Write(ref _visualRasterizer, value);
    }

    /// <summary>Gets or sets the optional host PNG encoder.</summary>
    public static IPngImageEncoder? PngEncoder
    {
        get => Volatile.Read(ref _pngEncoder);
        set => Volatile.Write(ref _pngEncoder, value);
    }

    /// <summary>Gets or sets the host decoder.</summary>
    public static IImageDecoder Decoder
    {
        get => Volatile.Read(ref _decoder) ?? throw new InvalidOperationException("The rendering host must register an image decoder before loading images.");
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Volatile.Write(ref _decoder, value);
        }
    }
}
