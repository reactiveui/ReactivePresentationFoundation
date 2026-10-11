// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Recognizes optional Weston command-line capabilities.</summary>
internal static class WestonCapabilities
{
    /// <summary>Checks whether the help output lists the headless fake-seat option.</summary>
    /// <param name="help">The help output from Weston.</param>
    /// <returns>Whether the exact option is listed.</returns>
    internal static bool SupportsFakeSeat(string help)
    {
        ArgumentNullException.ThrowIfNull(help);
        const string Option = "--fake-seat";
        foreach (var line in help.Split('\n'))
        {
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith(Option, StringComparison.Ordinal) &&
                (trimmed.Length == Option.Length || char.IsWhiteSpace(trimmed[Option.Length])))
            {
                return true;
            }
        }

        return false;
    }
}
