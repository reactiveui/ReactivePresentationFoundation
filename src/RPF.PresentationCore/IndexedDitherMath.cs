// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Distributes indexed color conversion errors.</summary>
internal static class IndexedDitherMath
{
    /// <summary>Distributes RGB error to the remaining pixels of the diffusion context.</summary>
    /// <param name="x">The current column.</param>
    /// <param name="width">The region width.</param>
    /// <param name="direction">The horizontal scan direction.</param>
    /// <param name="current">Current-row errors.</param>
    /// <param name="next">Next-row errors.</param>
    /// <param name="channels">The corrected blue, green and red channels.</param>
    /// <param name="color">The selected palette color.</param>
    internal static void SpreadColorError(int x, int width, int direction, int[] current, int[] next, (int Blue, int Green, int Red) channels, uint color)
    {
        const int GreenChannel = 1;
        const int RedChannel = 2;
        const int GreenShift = 8;
        const int RedShift = 16;
        SpreadError(channels.Blue - (byte)color, x, width, direction, 0, current, next);
        SpreadError(channels.Green - (byte)(color >> GreenShift), x, width, direction, GreenChannel, current, next);
        SpreadError(channels.Red - (byte)(color >> RedShift), x, width, direction, RedChannel, current, next);
    }

    /// <summary>Distributes one channel of Floyd–Steinberg error.</summary>
    /// <param name="error">The current error.</param>
    /// <param name="x">The current column.</param>
    /// <param name="width">The region width.</param>
    /// <param name="direction">The horizontal scan direction.</param>
    /// <param name="channel">The RGB channel offset.</param>
    /// <param name="current">Current-row errors.</param>
    /// <param name="next">Next-row errors.</param>
    private static void SpreadError(int error, int x, int width, int direction, int channel, int[] current, int[] next)
    {
        const int Components = 3;
        const int CurrentWeight = 7;
        const int OppositeWeight = 3;
        const int VerticalWeight = 5;
        int following = x + direction;
        int opposite = x - direction;
        if ((uint)following < (uint)width)
        {
            current[(following * Components) + channel] += error * CurrentWeight;
            next[(following * Components) + channel] += error;
        }

        if ((uint)opposite < (uint)width)
        {
            next[(opposite * Components) + channel] += error * OppositeWeight;
        }

        next[(x * Components) + channel] += error * VerticalWeight;
    }
}
