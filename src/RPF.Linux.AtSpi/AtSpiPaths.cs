// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Text;

namespace RPF.Linux.AtSpi;

/// <summary>Reads node ids out of object paths without turning the path into a string.</summary>
internal static class AtSpiPaths
{
    /// <summary>Reads the id from the UTF-8 path of a request.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isRoot">Whether the path names the application root.</param>
    /// <param name="id">The id of any other node.</param>
    /// <returns>Whether the path has the shape of a node path.</returns>
    internal static bool TryParse(ReadOnlySpan<byte> path, out bool isRoot, out uint id)
    {
        isRoot = false;
        id = 0;
        if (!path.StartsWith(AtSpiNames.ObjectPrefixSlashUtf8))
        {
            return false;
        }

        var segment = path[AtSpiNames.ObjectPrefixSlashUtf8.Length..];
        if (segment.SequenceEqual(AtSpiNames.RootSegmentUtf8))
        {
            isRoot = true;
            return true;
        }

        return Utf8Parser.TryParse(segment, out id, out var consumed) && consumed == segment.Length;
    }
}
