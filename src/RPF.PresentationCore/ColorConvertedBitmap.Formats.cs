// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Checks profile colour spaces against pixel formats and converts the supported pixel formats.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>The message used when a profile does not match the pixels it is paired with.</summary>
    private const string InvalidContextMessage = "Bitmap color context is not valid.";

    /// <summary>Checks the colour space of both profiles against the source and destination pixel formats.</summary>
    /// <param name="sourceFormat">The source pixel format.</param>
    /// <param name="sourceProfile">The source profile.</param>
    /// <param name="format">The destination pixel format.</param>
    /// <param name="destinationProfile">The destination profile.</param>
    private static void ValidateProfileSpaces(PixelFormat sourceFormat, byte[] sourceProfile, PixelFormat format, byte[] destinationProfile)
    {
        IccColorSpace? source = ProfileSpace(sourceProfile);
        if (source is IccColorSpace.Gray && IsUnsupportedPackedGray(sourceFormat))
        {
            throw new NotSupportedException(UnsupportedPixelFormatMessage);
        }

        if (source is not null && source != PixelSpace(sourceFormat))
        {
            throw new FileFormatException(InvalidContextMessage);
        }

        IccColorSpace? destination = ProfileSpace(destinationProfile);
        if (destination is null || destination == PixelSpace(format))
        {
            return;
        }

        throw new FileFormatException(InvalidContextMessage);
    }

    /// <summary>Reads the data colour space from an ICC header.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <returns>The colour space, or null when the header is too short or names another space.</returns>
    private static IccColorSpace? ProfileSpace(byte[] profile)
    {
        const int SpaceOffset = 16;
        const uint Gray = 0x47524159;
        const uint Rgb = 0x52474220;
        const uint Cmyk = 0x434D594B;
        uint space = profile.Length < SpaceOffset + sizeof(uint) ? 0 : BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(SpaceOffset));
        return space switch
        {
            Gray => IccColorSpace.Gray,
            Rgb => IccColorSpace.Rgb,
            Cmyk => IccColorSpace.Cmyk,
            _ => null,
        };
    }

    /// <summary>Gets the colour space of the samples of a pixel format.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The colour space.</returns>
    private static IccColorSpace PixelSpace(PixelFormat format)
    {
        if (format == PixelFormats.Gray8 || format == PixelFormats.Gray16 || format == PixelFormats.Gray32Float || IsUnsupportedPackedGray(format))
        {
            return IccColorSpace.Gray;
        }

        return format == PixelFormats.Cmyk32 ? IccColorSpace.Cmyk : IccColorSpace.Rgb;
    }

    /// <summary>Identifies sources whose native samples are read instead of the straight BGRA snapshot.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <returns>Whether the native samples are used.</returns>
    private static bool UsesNativeSamples(BitmapSource source) =>
        ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels && HasNativeLayout(source.Format);

    /// <summary>Identifies the formats whose samples are converted without first being reduced to eight-bit BGRA.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>Whether the native samples are used.</returns>
    private static bool HasNativeLayout(PixelFormat format) =>
        format.Id is PixelFormatId.Gray8 or PixelFormatId.Gray16 or PixelFormatId.Rgb48 or PixelFormatId.Rgba64 or PixelFormatId.Cmyk32 or PixelFormatId.Prgba64 or
            PixelFormatId.Gray32Float or PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Converts the pixels to the destination layout.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="format">The destination pixel format.</param>
    /// <param name="layout">The layout of the destination.</param>
    /// <returns>The tightly packed destination pixels.</returns>
    private static byte[] ConvertPixels(BitmapSource source, ColorContext sourceContext, ColorContext destinationContext, PixelFormat format, IccPixelLayout layout)
    {
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        bool native = UsesNativeSamples(source);
        if (native || layout.ColorChannels != IccPixelLayout.Bgra32.ColorChannels || layout.ChannelBytes != 1)
        {
            return ConvertWithPipeline(source, native, sourceContext, destinationContext, layout, width, height);
        }

        byte[] pixels = GetStraightPixels(source, width, height);
        byte[] bgra = ConvertStraight(sourceContext, destinationContext, pixels, width, height);
        if (format == PixelFormats.Pbgra32)
        {
            Premultiply(bgra);
        }

        return layout.BytesPerPixel == IccPixelLayout.Bgra32.BytesPerPixel ? bgra : IccPixelConverter.Repack(bgra, layout);
    }

    /// <summary>Converts straight eight-bit BGRA pixels, with the color management of Windows when it is there, as WPF does, and otherwise with the managed transform.</summary>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="pixels">The tightly packed straight-alpha BGRA pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The converted pixels.</returns>
    private static byte[] ConvertStraight(ColorContext sourceContext, ColorContext destinationContext, byte[] pixels, int width, int height)
    {
        byte[] converted = [];
        return OperatingSystem.IsWindows() && UsesSystemColor(sourceContext, destinationContext, pixels, width, height, out converted)
            ? converted
            : IccBitmapColorTransform.Convert(sourceContext, destinationContext, pixels, width, height);
    }

    /// <summary>Converts straight eight-bit BGRA pixels with the color management of Windows.</summary>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="pixels">The tightly packed straight-alpha BGRA pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="converted">Receives the converted pixels.</param>
    /// <returns>Whether Windows converted the pixels.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static bool UsesSystemColor(ColorContext sourceContext, ColorContext destinationContext, byte[] pixels, int width, int height, out byte[] converted)
    {
        converted = [];
        return RPF.Presentation.Native.InteropNative.Current is RPF.Presentation.Native.SystemInteropNative &&
            RPF.Presentation.Native.WicColorTransform.TryConvert(sourceContext.ProfileSnapshot, destinationContext.ProfileSnapshot, pixels, width, height, out converted);
    }

    /// <summary>Converts through the managed ICC pipeline, which covers gray and 16-bit samples.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="native">Whether to read the native samples of the source.</param>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="layout">The layout of the destination.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The tightly packed destination pixels.</returns>
    private static byte[] ConvertWithPipeline(BitmapSource source, bool native, ColorContext sourceContext, ColorContext destinationContext, IccPixelLayout layout, int width, int height)
    {
        IccPixelLayout from = IccPixelLayout.Bgra32;
        byte[] pixels;
        if (native)
        {
            _ = IccPixelLayout.TryGet(source.Format, out from);
            int stride = checked(width * from.BytesPerPixel);
            pixels = new byte[checked(stride * height)];
            source.CopyPixels(pixels, stride, 0);
        }
        else
        {
            pixels = GetStraightPixels(source, width, height);
        }

        var sourceStages = sourceContext.ReadStages();
        var destinationStages = destinationContext.ReadStages();
        if (sourceStages.Channels != from.ColorChannels || destinationStages.Channels != layout.ColorChannels)
        {
            throw new FileFormatException(InvalidContextMessage);
        }

        var transform = IccTransform.Create(sourceStages, destinationStages);
        return IccPixelConverter.Convert(transform, pixels, from, layout, width, height);
    }
}

#nullable restore annotations
