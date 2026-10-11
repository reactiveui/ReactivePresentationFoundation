// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Builds GIF extension blocks of an unassigned label that fill space freed by shorter metadata; decoders skip them.</summary>
internal static class GifExtensionFiller
{
    /// <summary>The extension introducer.</summary>
    private const byte ExtensionIntroducer = 0x21;

    /// <summary>The extension label no decoder assigns a meaning to.</summary>
    private const byte FillerLabel = 0xFC;

    /// <summary>The size of an empty extension: introducer, label and terminator.</summary>
    private const int EmptySize = 3;

    /// <summary>The size of an extension with one data sub-block around its data: introducer, label, length and terminator.</summary>
    private const int SubBlockOverhead = 4;

    /// <summary>The largest data sub-block.</summary>
    private const int MaxData = 255;

    /// <summary>The size of the largest filler extension.</summary>
    private const int MaxSize = MaxData + SubBlockOverhead;

    /// <summary>The number of sizes below which the remainder has to be checked.</summary>
    private const int Candidates = 5;

    /// <summary>Builds filler extensions that occupy an exact number of bytes.</summary>
    /// <param name="size">The number of bytes.</param>
    /// <returns>The filler bytes, or null when no combination of fillers has that size.</returns>
    internal static byte[]? Build(int size)
    {
        var result = new List<byte>(size);
        while (size > 0)
        {
            var take = Take(size);
            if (take == 0)
            {
                return null;
            }

            result.AddRange(One(take));
            size -= take;
        }

        return [.. result];
    }

    /// <summary>Chooses the size of the next filler so that the remainder can be filled too.</summary>
    /// <param name="size">The remaining bytes.</param>
    /// <returns>The size of the next filler, or 0 when the remainder cannot be filled.</returns>
    private static int Take(int size)
    {
        for (var take = Math.Min(size, MaxSize); take > Math.Max(0, Math.Min(size, MaxSize) - Candidates); take--)
        {
            if (IsValid(take) && IsValid(size - take))
            {
                return take;
            }
        }

        return 0;
    }

    /// <summary>Determines whether a number of bytes can be filled by one extension, or is empty.</summary>
    /// <param name="size">The size.</param>
    /// <returns>Whether the size is zero, three, or between five and the maximum.</returns>
    private static bool IsValid(int size) => size is 0 or EmptySize or (> SubBlockOverhead and <= MaxSize);

    /// <summary>Builds one filler extension.</summary>
    /// <param name="size">The size, which must satisfy <see cref="IsValid"/> and be above zero.</param>
    /// <returns>The extension bytes.</returns>
    private static byte[] One(int size)
    {
        var result = new byte[size];
        result[0] = ExtensionIntroducer;
        result[1] = FillerLabel;
        if (size > EmptySize)
        {
            result[EmptySize - 1] = (byte)(size - SubBlockOverhead);
        }

        return result;
    }
}
