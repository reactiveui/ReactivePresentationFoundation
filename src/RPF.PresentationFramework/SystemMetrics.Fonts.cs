// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Resolves the fonts of the desktop to the families that are installed.</summary>
internal static partial class SystemMetrics
{
    /// <summary>The family of the portable default font.</summary>
    private const string DefaultFontFamily = "Segoe UI";

    /// <summary>The size, in device-independent units, of the portable default font.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>The largest difference between two sizes that are the same size.</summary>
    private const double SizeTolerance = 0.0001;

    /// <summary>The fonts as they were last resolved, with the description they were resolved from.</summary>
    private static readonly ResolvedEntry?[] Resolved = new ResolvedEntry?[FontCount];

    /// <summary>The portable default fonts, which are never replaced.</summary>
    private static readonly ResolvedSystemFont?[] Defaults = new ResolvedSystemFont?[FontCount];

    /// <summary>Gets a font of the desktop.</summary>
    /// <param name="role">The font.</param>
    /// <returns>The font of the source with an installed family, or the portable default; the same instance until the font changes.</returns>
    internal static ResolvedSystemFont GetFont(SystemFontRole role)
    {
        var index = (int)role;
        if (!TryGetFont(role, out var description))
        {
            var fallback = new SystemFontDescription(DefaultFontFamily, DefaultFontSize, FontWeights.Normal, FontStyles.Normal);
            lock (Gate)
            {
                return Defaults[index] ??= Resolve(in fallback);
            }
        }

        lock (Gate)
        {
            if (Resolved[index] is { } known && known.Description == description)
            {
                return known.Font;
            }

            var font = Resolve(in description);
            Resolved[index] = new(description, font);
            return font;
        }
    }

    /// <summary>Checks whether a font family is installed.</summary>
    /// <param name="family">The name of the family.</param>
    /// <returns>True when the system font collection has the family.</returns>
    internal static bool HasFamily(string family)
    {
        var style = FontStyles.Normal;
        var weight = FontWeights.Normal;
        var stretch = FontStretches.Normal;
        return SystemFontResolver.ResolveFirst(family, null, ref style, ref weight, ref stretch).IsFound;
    }

    /// <summary>Checks whether two descriptions give the same font once their families are resolved to installed ones.</summary>
    /// <param name="first">The first description.</param>
    /// <param name="second">The second description.</param>
    /// <returns>True when a consumer of the font cannot tell them apart.</returns>
    private static bool ObservablyEqual(in SystemFontDescription first, in SystemFontDescription second) =>
        Math.Abs(first.Size - second.Size) < SizeTolerance && first.Weight == second.Weight && first.Style == second.Style &&
        first.IsUnderlined == second.IsUnderlined && first.IsStrikethrough == second.IsStrikethrough &&
        string.Equals(ResolveFamilyName(first.Family), ResolveFamilyName(second.Family), StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets the family a font description resolves to.</summary>
    /// <param name="family">The family the source named.</param>
    /// <returns>The family when the system has it, otherwise the portable default family.</returns>
    private static string ResolveFamilyName(string family) => HasFamily(family) ? family : DefaultFontFamily;

    /// <summary>Resolves a description to a font whose family is installed.</summary>
    /// <param name="description">The font of the source.</param>
    /// <returns>The font; its family is the one of the description when the system has it, otherwise the portable default family.</returns>
    private static ResolvedSystemFont Resolve(in SystemFontDescription description)
    {
        var family = HasFamily(description.Family) ? description.Family : DefaultFontFamily;
        TextDecorationCollection decorations;
        if (description.IsUnderlined && description.IsStrikethrough)
        {
            decorations = [.. TextDecorations.Underline, .. TextDecorations.Strikethrough];
            decorations.Freeze();
        }
        else if (description.IsUnderlined)
        {
            decorations = TextDecorations.Underline;
        }
        else if (description.IsStrikethrough)
        {
            decorations = TextDecorations.Strikethrough;
        }
        else
        {
            decorations = [];
            decorations.Freeze();
        }

        return new(new(family), description.Size, description.Weight, description.Style, decorations);
    }

    /// <summary>A font of the desktop, resolved to an installed family.</summary>
    /// <param name="Family">The family.</param>
    /// <param name="Size">The size in device-independent units.</param>
    /// <param name="Weight">The weight.</param>
    /// <param name="Style">The style.</param>
    /// <param name="TextDecorations">The frozen decorations.</param>
    internal sealed record ResolvedSystemFont(FontFamily Family, double Size, FontWeight Weight, FontStyle Style, TextDecorationCollection TextDecorations);

    /// <summary>A resolved font and the description it was resolved from.</summary>
    /// <param name="Description">The description the font of the source had.</param>
    /// <param name="Font">The font resolved from it.</param>
    private sealed record ResolvedEntry(SystemFontDescription Description, ResolvedSystemFont Font);
}
