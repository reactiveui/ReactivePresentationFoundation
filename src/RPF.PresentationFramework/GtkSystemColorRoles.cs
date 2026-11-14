// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Maps supported WPF roles to GTK theme symbols without inventing absent theme values.</summary>
internal static class GtkSystemColorRoles
{
    /// <summary>The GTK control background symbol.</summary>
    private const string Background = "theme_bg_color";

    /// <summary>The GTK control foreground symbol.</summary>
    private const string Foreground = "theme_fg_color";

    /// <summary>The GTK selection background symbol.</summary>
    private const string SelectionBackground = "theme_selected_bg_color";

    /// <summary>The GTK focused border symbol.</summary>
    private const string Border = "borders";

    /// <summary>Gets the native theme symbol candidates for each supported system role.</summary>
    internal static (string Role, string[] Symbols)[] Mappings { get; } =
    [
        ("WindowColor", ["theme_base_color"]),
        ("WindowTextColor", ["theme_text_color"]),
        ("ControlColor", [Background]),
        ("ControlTextColor", [Foreground]),
        ("GrayTextColor", ["insensitive_fg_color"]),
        ("HighlightColor", [SelectionBackground]),
        ("HighlightTextColor", ["theme_selected_fg_color"]),
        ("InactiveSelectionHighlight", ["theme_unfocused_selected_bg_color"]),
        ("InactiveSelectionHighlightText", ["theme_unfocused_selected_fg_color"]),
        ("ActiveCaptionColor", [SelectionBackground]),
        ("ActiveCaptionTextColor", ["theme_selected_fg_color"]),
        ("InactiveCaptionColor", ["theme_unfocused_bg_color", Background]),
        ("InactiveCaptionTextColor", ["theme_unfocused_fg_color", Foreground]),
        ("MenuColor", [Background]),
        ("MenuTextColor", [Foreground]),
        ("MenuBarColor", [Background]),
        ("MenuHighlightColor", [SelectionBackground]),
        ("InfoColor", ["tooltip_bg_color"]),
        ("InfoTextColor", ["tooltip_fg_color"]),
        ("HotTrackColor", ["link_color"]),
        ("ActiveBorderColor", [Border]),
        ("InactiveBorderColor", ["unfocused_borders", Border]),
        ("ControlDarkColor", [Border]),
        ("WindowFrameColor", [Border]),
    ];

    /// <summary>Resolves supported roles, leaving missing theme symbols to the system fallback.</summary>
    /// <param name="lookup">Looks up an optional native color by name.</param>
    /// <returns>The resolved role snapshot.</returns>
    internal static Dictionary<string, Color> Capture(Func<string, Color?> lookup)
    {
        Dictionary<string, Color> colors = [with(comparer: StringComparer.Ordinal)];
        foreach (var (role, symbols) in Mappings)
        {
            foreach (var symbol in symbols)
            {
                if (lookup(symbol) is Color color)
                {
                    colors[role] = color;
                    break;
                }
            }
        }

        return colors;
    }
}
