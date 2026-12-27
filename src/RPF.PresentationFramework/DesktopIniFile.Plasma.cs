// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows;

/// <summary>Reads the desktop Folder View containment from the Plasma layout.</summary>
internal sealed partial class DesktopIniFile
{
    /// <summary>The prefix left after removing the outer brackets of a containment header.</summary>
    private const string ContainmentPrefix = "Containments][";

    /// <summary>The Folder View default when the slider has never been moved.</summary>
    private const int DefaultIconIndex = 3;

    /// <summary>Finds the primary screen's Folder View, excluding panels, widgets and disconnected screens.</summary>
    /// <param name="activity">The current activity identifier, if available.</param>
    /// <param name="expandedSizes">Whether Plasma has migrated the maximum size from position six to nine.</param>
    /// <returns>The size in logical pixels, or null if the desktop cannot be identified.</returns>
    internal int? PlasmaIconSize(string? activity, bool expandedSizes)
    {
        string? selected = null;
        var ambiguous = false;
        foreach (var ((group, key), plugin) in _values)
        {
            if (key != "plugin" || plugin != "org.kde.plasma.folder" || !IsPrimaryDesktop(group))
            {
                continue;
            }

            var owner = Get(group, "activityId");
            if (!string.IsNullOrEmpty(activity) && !string.IsNullOrEmpty(owner))
            {
                if (string.Equals(owner, activity, StringComparison.Ordinal))
                {
                    return ReadFolderIconSize(group, expandedSizes);
                }

                continue;
            }

            ambiguous |= selected is not null;
            selected = group;
        }

        return selected is null || ambiguous ? null : ReadFolderIconSize(selected, expandedSizes);
    }

    /// <summary>Checks a top-level numeric containment group on screen zero.</summary>
    /// <param name="group">The configuration group.</param>
    /// <returns>Whether this is a primary desktop candidate.</returns>
    private bool IsPrimaryDesktop(string group) =>
        group.StartsWith(ContainmentPrefix, StringComparison.Ordinal)
        && uint.TryParse(group.AsSpan(ContainmentPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out _)
        && Get(group, "lastScreen") is null or "0";

    /// <summary>Maps the Folder View slider position to the Kirigami logical size.</summary>
    /// <param name="group">The selected desktop.</param>
    /// <param name="expandedSizes">Whether the extended slider is in use.</param>
    /// <returns>The logical size or null for a malformed setting.</returns>
    private int? ReadFolderIconSize(string group, bool expandedSizes)
    {
        var text = Get($"{group}][General", "iconSize");
        var index = DefaultIconIndex;
        if (text is not null && !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out index))
        {
            return null;
        }

        const int SmallMedium = 22;
        const int Medium = 32;
        const int Large = 48;
        const int Huge = 64;
        const int Enormous = 128;
        const int Maximum = 256;
        const int ExtraLarge = 96;
        const int ExtendedFirst = 160;
        const int ExtendedSecond = 192;
        const int ExtendedThird = 224;
        ReadOnlySpan<int> sizes = expandedSizes
            ? [SmallMedium, Medium, Large, Huge, ExtraLarge, Enormous, ExtendedFirst, ExtendedSecond, ExtendedThird, Maximum]
            : [SmallMedium, Medium, Large, Huge, ExtraLarge, Enormous, Maximum];
        return (uint)index < (uint)sizes.Length ? sizes[index] : null;
    }
}
