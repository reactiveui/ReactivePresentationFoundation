// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using RPF.Media;
using RPF.Wpf.Skia;
using SkiaSharp;
using System.Windows.Controls;

namespace MediaClockRasterProbe;

/// <summary>Compares real decoded leases and normal Skia drawing against independent stripe bytes.</summary>
internal static class RasterChecks
{
    internal const int Width = 64;
    internal const int Height = 16;
    private const int Channels = 4;
    private const int StripeWidth = 16;
    private const int MaximumChannel = 255;
    private const int RoundingHalf = 127;
    private const int PngQuality = 100;
    private const uint CrcPolynomial = 0xedb88320;
    private const int BitsPerByte = 8;
    private static readonly SKColor[] SourceColors = [new(255, 0, 0, 255), new(0, 255, 0, 128), new(0, 0, 255, 0), new(17, 33, 65, 77)];

    /// <summary>Checks every RGBA byte, genuine descriptor and timestamp of a retained native allocation.</summary>
    internal static FrameEvidence Frame(IMediaFrameLease lease)
    {
        var descriptor = lease.Descriptor;
        descriptor.Validate(MediaResourceBudget.Default.VideoBytes);
        ProbeFiles.Require(descriptor.Width == Width && descriptor.Height == Height, "Decoded fixture dimensions differ from independently generated 64x16 stripes.");
        ProbeFiles.Require(descriptor.RowBytes == Width * Channels && descriptor.ByteLength == Width * Height * Channels && lease.PixelAddress != 0, "The actual stripe lease has an unexpected allocation shape.");
        ProbeFiles.Require(descriptor.PresentationTime == TimeSpan.Zero && descriptor.Duration == TimeSpan.FromSeconds(1), "The real one-frame fixture must report its zero PTS and one-second packet duration.");
        var bytes = new byte[checked((int)descriptor.ByteLength)];
        Marshal.Copy(lease.PixelAddress, bytes, 0, bytes.Length);
        var expected = ExpectedBytes();
        ProbeFiles.Require(bytes.AsSpan().SequenceEqual(expected), "Decoded native bytes differ from the independently synthesized original RGBA stripes.");
        return new(descriptor, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), Crc(bytes));
    }

    /// <summary>Renders the actual MediaElement tree and checks every composited pixel before encoding it.</summary>
    internal static RasterEvidence Render(MediaElement element, string directory, string phase, bool visible)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            new SkiaVisualRenderer().Render(element, canvas);
        }

        CheckPixels(bitmap, visible);
        var samples = Samples(bitmap);
        var pixels = new byte[bitmap.ByteCount];
        Marshal.Copy(bitmap.GetPixels(), pixels, 0, pixels.Length);
        var path = Path.Combine(directory, $"{phase}.png");
        using (var image = SKImage.FromBitmap(bitmap))
        using (var png = image.Encode(SKEncodedImageFormat.Png, PngQuality) ?? throw new InvalidOperationException("Skia failed to encode actual raster output."))
        {
            ProbeFiles.Require(png.Size != 0, "Skia encoded an empty actual raster output.");
            using var stream = File.Create(path);
            png.SaveTo(stream);
        }

        return new(path, ProbeFiles.Hash(path), Convert.ToHexString(SHA256.HashData(pixels)).ToLowerInvariant(), Crc(pixels), samples);
    }

    /// <summary>Checks the entire raster, including transparent native blue revealing the white canvas.</summary>
    private static void CheckPixels(SKBitmap bitmap, bool visible)
    {
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var expected = visible ? OverWhite(SourceColors[x / StripeWidth]) : SKColors.White;
                ProbeFiles.Require(bitmap.GetPixel(x, y) == expected, $"Actual Skia pixel ({x},{y}) differs from independently calculated RGBA-over-white output; expected {expected}, got {bitmap.GetPixel(x, y)}.");
            }
        }
    }

    /// <summary>Computes rounded premultiplication and opaque source-over independently of the renderer.</summary>
    private static SKColor OverWhite(SKColor color)
    {
        static byte Blend(byte channel, byte alpha) => checked((byte)(((channel * alpha + RoundingHalf) / MaximumChannel) + MaximumChannel - alpha));
        return new(Blend(color.Red, color.Alpha), Blend(color.Green, color.Alpha), Blend(color.Blue, color.Alpha), MaximumChannel);
    }

    /// <summary>Records actual four stripe centers, not synthesized illustration colors.</summary>
    private static List<object> Samples(SKBitmap bitmap)
    {
        var result = new List<object>();
        for (var stripe = 0; stripe < SourceColors.Length; stripe++)
        {
            var x = stripe * StripeWidth + StripeWidth / 2;
            var y = Height / 2;
            var pixel = bitmap.GetPixel(x, y);
            result.Add(new { x, y, rgba = new[] { pixel.Red, pixel.Green, pixel.Blue, pixel.Alpha } });
        }

        return result;
    }

    /// <summary>Constructs the known independent fixture input; these bytes are never submitted to a provider.</summary>
    private static byte[] ExpectedBytes()
    {
        var bytes = new byte[Width * Height * Channels];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var color = SourceColors[x / StripeWidth];
                var offset = (y * Width + x) * Channels;
                bytes[offset] = color.Red;
                bytes[offset + 1] = color.Green;
                bytes[offset + 2] = color.Blue;
                bytes[offset + 3] = color.Alpha;
            }
        }

        return bytes;
    }

    /// <summary>Computes standard IEEE CRC32 over actual allocation bytes.</summary>
    private static string Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < BitsPerByte; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0 : CrcPolynomial);
            }
        }

        return (~crc).ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }
}

/// <summary>Records actual lease metadata and allocation identities.</summary>
internal sealed record FrameEvidence(MediaFrameDescriptor Descriptor, string Sha256, string Crc32);

/// <summary>Records actual encoded and raw raster identities and sampled pixels.</summary>
internal sealed record RasterEvidence(string Path, string PngSha256, string PixelSha256, string PixelCrc32, List<object> Samples);
