// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Combines a path component with the current-item policy of its preceding separator.</summary>
/// <param name="Name">The property name, indexer text, or an empty direct step.</param>
/// <param name="DrillIn">The current-item selection policy.</param>
/// <param name="Arguments">The raw parsed indexer arguments, or null for a property.</param>
internal readonly record struct BindingPathStep(string Name, PathDrillIn DrillIn, PropertyPathTextConversion.Argument[]? Arguments = null)
{
    /// <summary>Gets whether this component is an indexer.</summary>
    internal bool IsIndexer => Arguments is not null;

    /// <summary>Parses properties, indexers, and current-item separators in their original order.</summary>
    /// <param name="path">The structurally validated property path.</param>
    /// <returns>The ordered path steps.</returns>
    internal static BindingPathStep[] Parse(string? path)
    {
        var normalized = path?.Trim() ?? string.Empty;
        if (normalized is "" or "." or "/")
        {
            return [new(string.Empty, normalized == "/" ? PathDrillIn.Always : PathDrillIn.Never)];
        }

        return FromParts(PropertyPathTextConversion.ReadParts(normalized), normalized);
    }

    /// <summary>Creates steps while retaining converter-resolved accessors and original argument text.</summary>
    /// <param name="parts">The parsed path parts.</param>
    /// <param name="original">The original trimmed path.</param>
    /// <returns>The ordered path steps.</returns>
    internal static BindingPathStep[] FromParts(List<PropertyPathTextConversion.Part> parts, string original)
    {
        var result = new List<BindingPathStep>(parts.Count + 1);
        foreach (var part in parts)
        {
            var drillIn = GetDrillIn(part.OriginalSeparator, result.Count);
            var name = part.AccessorParameterIndex >= 0 ? $"({part.AccessorParameterIndex.ToString(System.Globalization.CultureInfo.InvariantCulture)})" : part.Text;
            result.Add(new(name, drillIn, part.IsIndexer ? [.. part.Arguments] : null));
        }

        // A trailing dot, like a trailing slash, introduces a direct step in WPF.
        if (original.EndsWith('.'))
        {
            result.Add(new(string.Empty, PathDrillIn.Never));
        }

        return [.. result];
    }

    /// <summary>Maps a separator to its current-item selection policy.</summary>
    /// <param name="separator">The original separator.</param>
    /// <param name="index">The current part index.</param>
    /// <returns>The current-item selection policy.</returns>
    private static PathDrillIn GetDrillIn(string separator, int index) => separator switch
    {
        "/" => PathDrillIn.Always,
        "." => PathDrillIn.Never,
        _ => index == 0 ? PathDrillIn.IfNeeded : PathDrillIn.Never,
    };
}
