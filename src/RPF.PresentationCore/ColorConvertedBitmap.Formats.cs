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
        return native || layout.ColorChannels != IccPixelLayout.Bgra32.ColorChannels || layout.ChannelBytes != 1
            ? ConvertWithPipeline(source, native, sourceContext, destinationContext, layout, width, height)
            : ConvertBytePixels(source, (sourceContext, destinationContext), format, layout);
    }

    /// <summary>Converts byte channels using the original WIC layouts when available.</summary>
    /// <param name="source">The pixel source.</param>
    /// <param name="contexts">The input and output profiles.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="layout">The destination channel layout.</param>
    /// <returns>The transformed pixels.</returns>
    private static byte[] ConvertBytePixels(BitmapSource source, (ColorContext Source, ColorContext Destination) contexts, PixelFormat format, IccPixelLayout layout)
    {
        var (sourceContext, destinationContext) = contexts;
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        byte[] pixels = null;
        if (OperatingSystem.IsWindows() && RPF.Presentation.Native.InteropNative.Current is RPF.Presentation.Native.SystemInteropNative)
        {
            var target = WicLayout(format, true);
            var input = WicSourceLayout(source);
            pixels = input == PixelFormats.Bgr24 ? CopyBgr24(source, width, height) : GetStraightPixels(source, width, height);
            if (RPF.Presentation.Native.WicColorTransform.TryConvert(sourceContext.ProfileSnapshot, destinationContext.ProfileSnapshot, pixels, width, height, (input, target), out byte[] converted))
            {
                return target == format ? converted : IccPixelConverter.Repack(converted, layout);
            }

            if (input == PixelFormats.Bgr24)
            {
                pixels = null;
            }
        }

        pixels ??= GetStraightPixels(source, width, height);
        byte[] bgra = IccBitmapColorTransform.Convert(sourceContext, destinationContext, pixels, width, height);
        if (format == PixelFormats.Pbgra32)
        {
            Premultiply(bgra);
        }

        return layout.BytesPerPixel == IccPixelLayout.Bgra32.BytesPerPixel ? bgra : IccPixelConverter.Repack(bgra, layout);
    }

    /// <summary>Selects the packed BGR or BGRA layout for color transformation.</summary>
    /// <param name="format">The requested layout.</param>
    /// <param name="output">Whether premultiplication is allowed.</param>
    /// <returns>The supported layout.</returns>
    private static PixelFormat WicLayout(PixelFormat format, bool output) =>
        format.Id is PixelFormatId.Bgr24 or PixelFormatId.Bgr32 || (output && format == PixelFormats.Pbgra32) ? format : PixelFormats.Bgra32;

    /// <summary>Selects the packed layout of the source pixels; the decoder supplies an encoded source without decoded pixels as BGRA.</summary>
    /// <param name="source">The pixel source.</param>
    /// <returns>The supported layout.</returns>
    private static PixelFormat WicSourceLayout(BitmapSource source) =>
        ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels ? WicLayout(source.Format, false) : PixelFormats.Bgra32;

    /// <summary>Preserves the source layout used by WIC to select its color transform.</summary>
    /// <param name="source">The packed BGR source.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>The packed three-channel pixels.</returns>
    private static byte[] CopyBgr24(BitmapSource source, int width, int height)
    {
        const int Channels = 3;
        var stride = checked(width * Channels);
        var pixels = new byte[checked(stride * height)];
        source.CopyPixels(pixels, stride, 0);
        return pixels;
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
