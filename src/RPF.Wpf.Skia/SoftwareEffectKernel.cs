// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0 WpfGfx/core/resources/BlurEffect.cpp and DropShadowEffect.cpp.
using System.Buffers;
using System.Numerics;
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia;

/// <summary>Applies the WPF software Gaussian passes to a transparent premultiplied BGRA layer.</summary>
internal static class SoftwareEffectKernel
{
    /// <summary>Maximum radius supported by the software effects.</summary>
    private const int MaximumRadius = 100;

    /// <summary>Number of bytes per premultiplied pixel.</summary>
    private const int Channels = 4;

    /// <summary>Red component in BGRA order.</summary>
    private const int Red = 2;

    /// <summary>Alpha component in BGRA order.</summary>
    private const int Alpha = 3;

    /// <summary>Number of symmetric sides of a kernel.</summary>
    private const int Sides = 2;

    /// <summary>The WPF radius spans three Gaussian standard deviations.</summary>
    private const double RadiusPerSigma = 3;

    /// <summary>Opacity is combined with two byte factors using fixed point arithmetic.</summary>
    private const int OpacityDivisor = 65_536;

    /// <summary>Processes a layer, retaining the source pixels for the final shadow composite.</summary>
    /// <param name="layer">The source and destination bitmap.</param>
    /// <param name="effect">The software effect.</param>
    /// <param name="scale">The smaller device scale.</param>
    internal static void Apply(SKBitmap layer, Effect effect, double scale)
    {
        var shadow = effect as DropShadowEffect;
        var radius = shadow?.BlurRadius ?? ((BlurEffect)effect).Radius;
        var size = (int)Math.Clamp(Math.Truncate(radius) * scale, 0, MaximumRadius);
        var source = layer.GetPixelSpan();
        if (size == 0 && shadow is null)
        {
            return;
        }

        if (effect is BlurEffect { KernelType: KernelType.Box })
        {
            BoxBlur(layer, size);
            layer.NotifyPixelsChanged();
            return;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(source.Length);
        try
        {
            Span<float> storage = stackalloc float[(Sides * MaximumRadius) + 1];
            var weights = storage[..((Sides * size) + 1)];
            FillWeights(weights, size);
            var vertical = buffer.AsSpan(0, source.Length);
            var width = layer.Width;
            var height = layer.Height;
            for (var y = 0; y < height; y++)
            {
                FilterRow(source, vertical, width, y, height, weights, shadow is not null);
            }

            if (shadow is not null)
            {
                Composite(layer, vertical, weights, shadow, scale);
            }
            else
            {
                for (var y = 0; y < height; y++)
                {
                    var offset = y * layer.RowBytes;
                    var row = vertical.Slice(offset, layer.RowBytes);
                    for (var x = 0; x < width; x++)
                    {
                        Write(source, offset + (x * Channels), Sample(row, x, width, Channels, 0, weights));
                    }
                }
            }

            layer.NotifyPixelsChanged();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>Computes the finite Gaussian with its missing mass shared equally across taps.</summary>
    /// <param name="weights">The full symmetric kernel.</param>
    /// <param name="radius">The device radius.</param>
    private static void FillWeights(Span<float> weights, int radius)
    {
        if (radius == 0)
        {
            weights[0] = 1;
            return;
        }

        var sigma = radius / RadiusPerSigma;
        var factor = 1 / (sigma * Math.Sqrt(Math.Tau));
        var sum = 0D;
        for (var i = 0; i <= radius; i++)
        {
            var weight = (float)(factor * Math.Exp(-(i * i) / ((sigma * sigma) + (sigma * sigma))));
            weights[radius + i] = weight;
            weights[radius - i] = weight;
            sum += i == 0 ? weight : Sides * weight;
        }

        var correction = (float)((1 - sum) / weights.Length);
        for (var i = 0; i < weights.Length; i++)
        {
            weights[i] += correction;
        }
    }

    /// <summary>Quantizes the vertical pass before the horizontal pass reads it.</summary>
    /// <param name="source">The input layer.</param>
    /// <param name="output">Intermediate pixels.</param>
    /// <param name="width">Layer width.</param>
    /// <param name="y">Output row.</param>
    /// <param name="height">Layer height.</param>
    /// <param name="weights">Kernel taps.</param>
    /// <param name="alphaOnly">Whether only shadow coverage is needed.</param>
    private static void FilterRow(ReadOnlySpan<byte> source, Span<byte> output, int width, int y, int height, ReadOnlySpan<float> weights, bool alphaOnly)
    {
        var stride = width * Channels;
        for (var x = 0; x < stride; x += Channels)
        {
            var index = (y * stride) + x;
            if (alphaOnly)
            {
                output[index + Alpha] = SampleAlpha(source, y, height, stride, x + Alpha, weights);
            }
            else
            {
                Write(output, index, Sample(source, y, height, stride, x, weights));
            }
        }
    }

    /// <summary>Samples a row or column with transparent borders.</summary>
    /// <param name="pixels">Pixel data.</param>
    /// <param name="position">Centre along this axis.</param>
    /// <param name="extent">Axis length.</param>
    /// <param name="stride">Bytes between taps.</param>
    /// <param name="offset">First pixel offset.</param>
    /// <param name="weights">Kernel taps.</param>
    /// <returns>Accumulated channels.</returns>
    private static Vector4 Sample(ReadOnlySpan<byte> pixels, int position, int extent, int stride, int offset, ReadOnlySpan<float> weights)
    {
        var first = position - (weights.Length / Sides);
        var end = Math.Min(weights.Length, extent - first);
        var sum = Vector4.Zero;
        for (var i = Math.Max(0, -first); i < end; i++)
        {
            var p = offset + ((first + i) * stride);
            sum += new Vector4(pixels[p], pixels[p + 1], pixels[p + Red], pixels[p + Alpha]) * weights[i];
        }

        return sum;
    }

    /// <summary>Samples shadow coverage without filtering unused color channels.</summary>
    /// <param name="pixels">Pixel data.</param>
    /// <param name="position">Centre along this axis.</param>
    /// <param name="extent">Axis length.</param>
    /// <param name="stride">Bytes between taps.</param>
    /// <param name="offset">First alpha offset.</param>
    /// <param name="weights">Kernel taps.</param>
    /// <returns>The rounded alpha.</returns>
    private static byte SampleAlpha(ReadOnlySpan<byte> pixels, int position, int extent, int stride, int offset, ReadOnlySpan<float> weights)
    {
        var first = position - (weights.Length / Sides);
        var end = Math.Min(weights.Length, extent - first);
        var sum = 0F;
        for (var i = Math.Max(0, -first); i < end; i++)
        {
            sum += pixels[offset + ((first + i) * stride)] * weights[i];
        }

        return (byte)Math.Clamp(MathF.Round(sum), 0, byte.MaxValue);
    }

    /// <summary>Packs one rounded BGRA sample.</summary>
    /// <param name="pixels">Output layer.</param>
    /// <param name="index">Pixel address.</param>
    /// <param name="value">Channel sums.</param>
    private static void Write(Span<byte> pixels, int index, Vector4 value)
    {
        var rounded = Vector4.Clamp(Vector4.Round(value), Vector4.Zero, new(byte.MaxValue));
        pixels[index] = (byte)rounded.X;
        pixels[index + 1] = (byte)rounded.Y;
        pixels[index + Red] = (byte)rounded.Z;
        pixels[index + Alpha] = (byte)rounded.W;
    }

    /// <summary>WPF software effects consume linear color components.</summary>
    /// <param name="value">The linear channel.</param>
    /// <returns>The clamped channel.</returns>
    private static int ToChannel(float value) => (int)MathF.Round(Math.Clamp(value, 0, 1) * byte.MaxValue);

    /// <summary>Maintains exact column sums and rounds once after averaging the full square.</summary>
    /// <param name="layer">The layer with transparent margins.</param>
    /// <param name="radius">The device radius.</param>
    private static void BoxBlur(SKBitmap layer, int radius)
    {
        var width = layer.Width;
        var height = layer.Height;
        var stride = layer.RowBytes;
        var pixels = layer.GetPixelSpan();
        var buffer = ArrayPool<byte>.Shared.Rent(pixels.Length);
        var columns = ArrayPool<Vector4>.Shared.Rent(width);
        try
        {
            pixels.CopyTo(buffer);
            var sums = columns.AsSpan(0, width);
            sums.Clear();
            var diameter = (Sides * radius) + 1;
            var area = diameter * diameter;
            for (var y = -radius; y < height; y++)
            {
                var incoming = y + radius;
                var outgoing = incoming - diameter;
                if (incoming < height)
                {
                    UpdateColumns(buffer.AsSpan(incoming * stride, stride), sums, 1);
                }

                if (outgoing >= 0)
                {
                    UpdateColumns(buffer.AsSpan(outgoing * stride, stride), sums, -1);
                }

                if (y >= 0)
                {
                    AverageRow(sums, pixels.Slice(y * stride, stride), radius, area);
                }
            }
        }
        finally
        {
            ArrayPool<Vector4>.Shared.Return(columns);
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>Updates the moving window by a single row.</summary>
    /// <param name="row">Incoming or outgoing pixels.</param>
    /// <param name="columns">Totals over the active rows.</param>
    /// <param name="sign">Positive for additions, negative for removals.</param>
    private static void UpdateColumns(ReadOnlySpan<byte> row, Span<Vector4> columns, int sign)
    {
        for (var x = 0; x < columns.Length; x++)
        {
            var p = x * Channels;
            columns[x] += new Vector4(row[p], row[p + 1], row[p + Red], row[p + Alpha]) * sign;
        }
    }

    /// <summary>Averages the active columns over each horizontal window.</summary>
    /// <param name="columns">Vertical totals.</param>
    /// <param name="row">Destination row.</param>
    /// <param name="radius">Half width.</param>
    /// <param name="area">Kernel area.</param>
    private static void AverageRow(ReadOnlySpan<Vector4> columns, Span<byte> row, int radius, int area)
    {
        var sum = Vector4.Zero;
        for (var x = -radius; x < columns.Length; x++)
        {
            if (x + radius < columns.Length)
            {
                sum += columns[x + radius];
            }

            if (x > radius)
            {
                sum -= columns[x - radius - 1];
            }

            if (x >= 0)
            {
                Write(row, x * Channels, sum / area);
            }
        }
    }

    /// <summary>Blends the translated shadow behind the original premultiplied layer.</summary>
    /// <param name="layer">Input and output bitmap.</param>
    /// <param name="vertical">Vertical alpha results.</param>
    /// <param name="weights">Kernel taps.</param>
    /// <param name="shadow">Shadow parameters.</param>
    /// <param name="scale">Device scale.</param>
    private static void Composite(SKBitmap layer, ReadOnlySpan<byte> vertical, ReadOnlySpan<float> weights, DropShadowEffect shadow, double scale)
    {
        var (dx, dy) = SkiaEffectPaints.GetShadowOffset(shadow);
        var shiftX = (int)(float)(dx * scale);
        var shiftY = (int)(float)(dy * scale);
        var opacity = (int)(Math.Clamp(shadow.Opacity, 0, 1) * byte.MaxValue);
        var color = shadow.Color;
        var blue = ToChannel(color.ScB);
        var green = ToChannel(color.ScG);
        var red = ToChannel(color.ScR);
        var pixels = layer.GetPixelSpan();
        var width = layer.Width;
        var height = layer.Height;
        var stride = layer.RowBytes;
        for (var y = Math.Max(0, shiftY); y < Math.Min(height, height + shiftY); y++)
        {
            var offset = ((y - shiftY) * stride) + Alpha;
            for (var x = 0; x < width; x++)
            {
                var p = (y * stride) + (x * Channels);
                var remaining = byte.MaxValue - pixels[p + Alpha];
                if (remaining == 0)
                {
                    continue;
                }

                var alpha = SampleAlpha(vertical, x - shiftX, width, Channels, offset, weights);
                var coverage = alpha * remaining * opacity / OpacityDivisor;
                pixels[p] += (byte)(coverage * blue / byte.MaxValue);
                pixels[p + 1] += (byte)(coverage * green / byte.MaxValue);
                pixels[p + Red] += (byte)(coverage * red / byte.MaxValue);
                pixels[p + Alpha] += (byte)coverage;
            }
        }
    }
}
