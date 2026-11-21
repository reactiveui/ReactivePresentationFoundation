// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Reads an image file from a stream and writes the edited bytes back to the same position.</summary>
internal static class InPlaceStreamFile
{
    /// <summary>The maximum size of a file the in-place writers read.</summary>
    private const int MaxFileBytes = 32 * 1024 * 1024;

    /// <summary>Reads the file that starts at a position of a stream.</summary>
    /// <param name="stream">The seekable stream.</param>
    /// <param name="start">The position of the file.</param>
    /// <returns>The file bytes.</returns>
    internal static byte[] Read(Stream stream, long start)
    {
        stream.Position = start;
        var file = new byte[(int)Math.Min(stream.Length - start, MaxFileBytes)];
        stream.ReadExactly(file);
        return file;
    }

    /// <summary>Writes the edited file over the original bytes.</summary>
    /// <param name="stream">The writable, seekable stream.</param>
    /// <param name="start">The position of the file.</param>
    /// <param name="file">The edited file, of the same length as the original.</param>
    internal static void Write(Stream stream, long start, byte[] file)
    {
        stream.Position = start;
        stream.Write(file);
        stream.Flush();
    }
}
