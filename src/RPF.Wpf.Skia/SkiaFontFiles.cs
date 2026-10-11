// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Remembers the font file and face index of each face loaded from a file, which a native face does not report.</summary>
internal static class SkiaFontFiles
{
    /// <summary>The number of bits the named variable instance is shifted by in a Fontconfig face index.</summary>
    private const int InstanceShift = 16;

    /// <summary>The mask of the collection face in a Fontconfig face index.</summary>
    private const int FaceMask = 0xFFFF;

    /// <summary>The file and face index of each face.</summary>
    private static readonly ConditionalWeakTable<SKTypeface, FontFileReference> Paths = [];

    /// <summary>Remembers the file a face was loaded from when the face is the default instance of a face of the file.</summary>
    /// <param name="face">The loaded face, or null.</param>
    /// <param name="path">The font file.</param>
    /// <param name="index">The Fontconfig index of the face: the low 16 bits select the face of a collection, the upper bits a variable instance.</param>
    /// <returns>The face.</returns>
    internal static SKTypeface? Record(SKTypeface? face, string path, int index)
    {
        if (face is not null && index >> InstanceShift == 0)
        {
            Paths.AddOrUpdate(face, new(path, index & FaceMask));
        }

        return face;
    }

    /// <summary>Finds the font file and face index of a face.</summary>
    /// <param name="face">The face.</param>
    /// <returns>The path and the index of the face within the file, or a null path when the face was not loaded from a plain font file.</returns>
    internal static (string? Path, int FaceIndex) Find(SKTypeface face) => Paths.TryGetValue(face, out var file) ? (file.Path, file.FaceIndex) : (null, 0);

    /// <summary>The file and face index a face was loaded from.</summary>
    /// <param name="Path">The font file.</param>
    /// <param name="FaceIndex">The index of the face within the file.</param>
    private sealed record FontFileReference(string Path, int FaceIndex);
}
