// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Validates managed paths before Unix filesystem or native string conversion.</summary>
internal static class UnixFileSystemPath
{
    /// <summary>Rejects UTF-16 that cannot round-trip as UTF-8.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Rejects a path that would identify a different Unix filename when encoded.</summary>
    /// <param name="path">The managed path, if any.</param>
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

    /// <summary>Resolves a directory link without changing non-link path spelling.</summary>
    /// <param name="path">An existing directory path.</param>
    /// <returns>The final link target, or the original path when it is not a link.</returns>
    internal static string ResolveDirectoryLink(string path)
    {
        var lookup = path;
        while (Path.EndsInDirectorySeparator(lookup))
        {
            var trimmed = Path.TrimEndingDirectorySeparator(lookup);
            if (trimmed.Length == lookup.Length)
            {
                break;
            }

            lookup = trimmed;
        }

        return Directory.ResolveLinkTarget(lookup, returnFinalTarget: true)?.FullName ?? path;
    }
}
