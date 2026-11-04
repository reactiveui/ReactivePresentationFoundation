// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Converts GTK's native Unix filesystem paths to usable .NET paths.</summary>
internal static class GtkFileSystemPath
{
    /// <summary>Rejects bytes that cannot round-trip through .NET's Unix path encoding.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Rejects managed paths that would change when encoded for the Unix filesystem.</summary>
    /// <param name="path">The managed path to validate, if any.</param>
    internal static void Validate(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            _ = StrictUtf8.GetByteCount(path);
        }
        catch (EncoderFallbackException exception)
        {
            throw new IOException("The filesystem path cannot be represented as a .NET UTF-8 path.", exception);
        }
    }

    /// <summary>Decodes a borrowed, null-terminated native path.</summary>
    /// <param name="path">The native filesystem bytes.</param>
    /// <returns>The equivalent managed path.</returns>
    internal static unsafe string Decode(nint path)
    {
        try
        {
            return StrictUtf8.GetString(MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)path));
        }
        catch (DecoderFallbackException exception)
        {
            throw new IOException("The filesystem path cannot be represented as a .NET UTF-8 path.", exception);
        }
    }
}
