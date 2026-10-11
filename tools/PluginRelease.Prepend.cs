// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for Prepend.</summary>
    /// <param name="prefix">The prefix value.</param>
    /// <param name="arguments">The arguments value.</param>
    /// <returns>The requested release value.</returns>
    private static List<string> Prepend(string[] prefix, IEnumerable<string> arguments)
    {
        var result = new List<string>(prefix);
        result.AddRange(arguments);
        return result;
    }
}
