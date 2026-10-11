// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies optional GTK theme roles preserve desktop fallback behavior.</summary>
public sealed class GtkSystemColorTests
{
    /// <summary>Absent symbolic colors leave the system fallback in control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingThemeSymbolsAreNotInvented()
    {
        var colors = Capture(static _ => null);
        await Assert.That(colors.Count).IsEqualTo(0);
    }

    /// <summary>Theme backgrounds and selection colors preserve distinct roles and exact channels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionAndWindowRolesUseTheDesktopSymbols()
    {
        var colors = Capture(static name => name switch
        {
            "theme_base_color" => Colors.Beige,
            "theme_selected_bg_color" => Colors.Green,
            "theme_unfocused_selected_bg_color" => Colors.Gray,
            _ => null,
        });
        await Assert.That(colors["WindowColor"]).IsEqualTo(Colors.Beige);
        await Assert.That(colors["HighlightColor"]).IsEqualTo(Colors.Green);
        await Assert.That(colors["InactiveSelectionHighlight"]).IsEqualTo(Colors.Gray);
        await Assert.That(colors.ContainsKey("WindowTextColor")).IsFalse();
    }

    /// <summary>Unfocused roles use a theme fallback only when the preferred symbol is absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnfocusedCaptionPrefersItsOwnThemeColor()
    {
        var colors = Capture(static name => name switch
        {
            "theme_unfocused_bg_color" => Colors.Gray,
            "theme_bg_color" => Colors.Beige,
            "theme_fg_color" => Colors.Black,
            _ => null,
        });
        await Assert.That(colors["InactiveCaptionColor"]).IsEqualTo(Colors.Gray);
        await Assert.That(colors["InactiveCaptionTextColor"]).IsEqualTo(Colors.Black);
        await Assert.That(colors["ControlColor"]).IsEqualTo(Colors.Beige);
    }

    /// <summary>Window borders use the theme's focused and unfocused symbols, with a focused fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BorderRolesUseFocusedAndUnfocusedThemeColors()
    {
        var distinct = Capture(static name => name switch
        {
            "borders" => Colors.Black,
            "unfocused_borders" => Colors.Gray,
            _ => null,
        });
        var fallback = Capture(static name => name == "borders" ? Colors.Black : null);
        await Assert.That(distinct["ActiveBorderColor"]).IsEqualTo(Colors.Black);
        await Assert.That(distinct["InactiveBorderColor"]).IsEqualTo(Colors.Gray);
        await Assert.That(fallback["InactiveBorderColor"]).IsEqualTo(Colors.Black);
    }

    /// <summary>Invokes the internal snapshot resolver without loading GTK.</summary>
    /// <param name="lookup">The injected native symbol reader.</param>
    /// <returns>The managed role snapshot.</returns>
    private static Dictionary<string, Color> Capture(Func<string, Color?> lookup)
    {
        var type = typeof(SystemColors).Assembly.GetType("RPF.Presentation.GtkSystemColorRoles", throwOnError: true)!;
        var method = type.GetMethod(nameof(Capture), BindingFlags.Static | BindingFlags.NonPublic)!;
        var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        method.CreateDelegate<Action<Func<string, Color?>, Dictionary<string, Color>>>()(lookup, colors);
        return colors;
    }
}
