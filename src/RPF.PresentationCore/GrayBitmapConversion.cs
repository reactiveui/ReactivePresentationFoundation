// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Converts straight-alpha BGRA pixels to WPF grayscale.</summary>
internal static partial class GrayBitmapConversion
{
    /// <summary>Converts BGRA pixels to eight-bit grayscale, ignoring alpha.</summary>
    /// <param name="pixels">Tightly packed BGRA source pixels.</param>
    /// <returns>The grayscale pixels.</returns>
    internal static byte[] ToGray8(byte[] pixels)
    {
        const int Channels = 4;
        const int RedOffset = 2;
        const int Half = 2;
        var result = new byte[pixels.Length / Channels];
        for (int i = 0; i < result.Length; i++)
        {
            int offset = i * Channels;
            float redGreen = s_red[pixels[offset + RedOffset]] + s_green[pixels[offset + 1]];
            float luminance = redGreen + s_blue[pixels[offset]];
            int low = 0;
            int high = byte.MaxValue;
            while (low < high)
            {
                int middle = (low + high) / Half;
                if (luminance >= s_thresholds[middle])
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            result[i] = (byte)low;
        }

        return result;
    }
}
