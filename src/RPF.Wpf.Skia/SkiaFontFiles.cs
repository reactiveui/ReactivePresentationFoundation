// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Remembers the font file of each face loaded from a file, which a native face does not report.</summary>
internal static class SkiaFontFiles
{
    /// <summary>The path of the font file of each face.</summary>
    private static readonly ConditionalWeakTable<SKTypeface, string> Paths = [];

    /// <summary>Remembers the file a face was loaded from when the file holds the face as a single default instance.</summary>
    /// <param name="face">The loaded face, or null.</param>
    /// <param name="path">The font file.</param>
    /// <param name="index">The Fontconfig index of the face: the face of a collection and the variable instance.</param>
    /// <returns>The face.</returns>
    internal static SKTypeface? Record(SKTypeface? face, string path, int index)
    {
        if (face is not null && index == 0)
        {
            Paths.AddOrUpdate(face, path);
        }

        return face;
    }

    /// <summary>Finds the font file of a face.</summary>
    /// <param name="face">The face.</param>
    /// <returns>The path, or null when the face was not loaded from a plain font file.</returns>
    internal static string? Find(SKTypeface face) => Paths.TryGetValue(face, out var path) ? path : null;
}
