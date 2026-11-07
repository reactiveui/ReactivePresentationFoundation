// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media;

/// <summary>Checks the supported subset of escaped application font-resource paths.</summary>
internal static class OpenTypeFontResourcePath
{
    /// <summary>Checks whether a path contains an escape other than an encoded space.</summary>
    /// <param name="path">The escaped path.</param>
    /// <returns>Whether the path contains an unsupported escape.</returns>
    internal static bool HasUnsupportedEscape(string path)
    {
        const int lastEscapeOffset = 2;
        for (var index = 0; index < path.Length; index++)
        {
            if (path[index] != '%')
            {
                continue;
            }

            if (index + lastEscapeOffset >= path.Length || path[index + 1] != '2' || path[index + lastEscapeOffset] != '0')
            {
                return true;
            }

            index += lastEscapeOffset;
        }

        return false;
    }
}
