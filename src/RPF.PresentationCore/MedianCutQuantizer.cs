// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Builds an optimal palette from BGRA pixels with a median cut quantizer.</summary>
/// <remarks>
/// The palette is not byte-identical to the one WIC builds for <c>WICBitmapPaletteTypeMedianCut</c>: WIC does not document its box selection, split point or ordering.
/// Images that fit into the requested number of colours keep every colour exactly, in order of first appearance.
/// </remarks>
internal static class MedianCutQuantizer
{
    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int Channels = 4;

    /// <summary>The offset of red in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The shift of red in a packed colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in a packed colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The axis of the blue channel.</summary>
    private const int BlueAxis = 2;

    /// <summary>The fewest colours a box can hold and still be split.</summary>
    private const int MinimumBoxLength = 2;

    /// <summary>The number of colour channels.</summary>
    private const int AxisCount = 3;

    /// <summary>The shift that places a channel value above the colour index in a sort key.</summary>
    private const int KeyShift = 32;

    /// <summary>Creates a palette of at most the requested number of colours.</summary>
    /// <param name="bgra">The straight-alpha BGRA pixels.</param>
    /// <param name="maxColors">The largest number of palette entries.</param>
    /// <returns>The opaque palette colours.</returns>
    internal static Color[] CreatePalette(ReadOnlySpan<byte> bgra, int maxColors)
    {
        var counts = new Dictionary<int, int>();
        var colors = new List<int>();
        for (int offset = 0; offset + Channels <= bgra.Length; offset += Channels)
        {
            int rgb = (bgra[offset + RedOffset] << RedShift) | (bgra[offset + 1] << GreenShift) | bgra[offset];
            if (counts.TryGetValue(rgb, out int count))
            {
                counts[rgb] = count + 1;
                continue;
            }

            counts[rgb] = 1;
            colors.Add(rgb);
        }

        return colors.Count <= maxColors ? ToColors(colors) : Split(colors, counts, maxColors);
    }

    /// <summary>Converts packed colours to colour values.</summary>
    /// <param name="colors">The packed RGB colours.</param>
    /// <returns>The colours.</returns>
    private static Color[] ToColors(List<int> colors)
    {
        var result = new Color[colors.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = FromRgb(colors[i]);
        }

        return result;
    }

    /// <summary>Converts a packed colour.</summary>
    /// <param name="rgb">The packed RGB colour.</param>
    /// <returns>The colour.</returns>
    private static Color FromRgb(int rgb) => Color.FromRgb((byte)(rgb >> RedShift), (byte)(rgb >> GreenShift), (byte)rgb);

    /// <summary>Reads one channel of a packed colour.</summary>
    /// <param name="rgb">The packed RGB colour.</param>
    /// <param name="axis">The channel: zero for red, one for green, two for blue.</param>
    /// <returns>The channel value.</returns>
    private static int Channel(int rgb, int axis) => (rgb >> (RedShift - (axis * GreenShift))) & byte.MaxValue;

    /// <summary>Splits the colour set into the requested number of boxes and averages each one.</summary>
    /// <param name="colors">The distinct packed colours.</param>
    /// <param name="counts">The pixel count of each colour.</param>
    /// <param name="maxColors">The number of boxes.</param>
    /// <returns>The box centroids.</returns>
    private static Color[] Split(List<int> colors, Dictionary<int, int> counts, int maxColors)
    {
        int[] order = new int[colors.Count];
        long[] weights = new long[colors.Count];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = colors[i];
            weights[i] = counts[colors[i]];
        }

        var boxes = new List<(int Start, int Length)> { (0, order.Length) };
        while (boxes.Count < maxColors)
        {
            int best = PickBox(boxes, weights);
            if (best < 0)
            {
                break;
            }

            var box = boxes[best];
            int half = SortAndFindMedian(order, weights, box);
            boxes[best] = (box.Start, half);
            boxes.Add((box.Start + half, box.Length - half));
        }

        var result = new Color[boxes.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = Centroid(order, weights, boxes[i]);
        }

        return result;
    }

    /// <summary>Chooses the splittable box with the largest pixel population.</summary>
    /// <param name="boxes">The boxes.</param>
    /// <param name="weights">The pixel counts parallel to the colours.</param>
    /// <returns>The box index, or -1 when no box holds more than one colour.</returns>
    private static int PickBox(List<(int Start, int Length)> boxes, long[] weights)
    {
        int best = -1;
        long bestWeight = -1;
        for (int i = 0; i < boxes.Count; i++)
        {
            var (start, length) = boxes[i];
            if (length < MinimumBoxLength)
            {
                continue;
            }

            long weight = 0;
            for (int j = start; j < start + length; j++)
            {
                weight += weights[j];
            }

            if (weight > bestWeight)
            {
                bestWeight = weight;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Sorts a box along its widest channel and returns the number of colours in the lower half.</summary>
    /// <param name="order">The colours.</param>
    /// <param name="weights">The pixel counts parallel to the colours.</param>
    /// <param name="box">The box.</param>
    /// <returns>The size of the lower half, at least one and less than the box length.</returns>
    private static int SortAndFindMedian(int[] order, long[] weights, (int Start, int Length) box)
    {
        int axis = WidestAxis(order, box);
        long[] keys = new long[box.Length];
        long[] items = new long[box.Length];
        for (int i = 0; i < box.Length; i++)
        {
            int color = order[box.Start + i];
            keys[i] = ((long)Channel(color, axis) << KeyShift) | (uint)color;
            items[i] = weights[box.Start + i];
        }

        Array.Sort(keys, items);
        long total = 0;
        for (int i = 0; i < box.Length; i++)
        {
            order[box.Start + i] = (int)(keys[i] & uint.MaxValue);
            weights[box.Start + i] = items[i];
            total += items[i];
        }

        long running = 0;
        for (int i = 0; i < box.Length - 1; i++)
        {
            running += items[i];
            if ((running << 1) >= total)
            {
                return i + 1;
            }
        }

        return box.Length - 1;
    }

    /// <summary>Finds the channel with the widest range inside a box.</summary>
    /// <param name="order">The colours.</param>
    /// <param name="box">The box.</param>
    /// <returns>The channel: zero for red, one for green, two for blue.</returns>
    private static int WidestAxis(int[] order, (int Start, int Length) box)
    {
        int bestAxis = 1;
        int bestRange = -1;
        for (int axis = 0; axis < AxisCount; axis++)
        {
            int low = byte.MaxValue;
            int high = 0;
            for (int i = box.Start; i < box.Start + box.Length; i++)
            {
                int value = Channel(order[i], axis);
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }

            if (high - low > bestRange)
            {
                bestRange = high - low;
                bestAxis = axis;
            }
        }

        return bestAxis;
    }

    /// <summary>Averages a box weighted by pixel population, rounding to nearest.</summary>
    /// <param name="order">The colours.</param>
    /// <param name="weights">The pixel counts parallel to the colours.</param>
    /// <param name="box">The box.</param>
    /// <returns>The centroid colour.</returns>
    private static Color Centroid(int[] order, long[] weights, (int Start, int Length) box)
    {
        long total = 0;
        long red = 0;
        long green = 0;
        long blue = 0;
        for (int i = box.Start; i < box.Start + box.Length; i++)
        {
            total += weights[i];
            red += weights[i] * Channel(order[i], 0);
            green += weights[i] * Channel(order[i], 1);
            blue += weights[i] * Channel(order[i], BlueAxis);
        }

        long half = total >> 1;
        return Color.FromRgb((byte)((red + half) / total), (byte)((green + half) / total), (byte)((blue + half) / total));
    }
}
