// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias royale;

using System.ComponentModel;
using DataGridHeaderBorder = royale::Microsoft.Windows.Themes.DataGridHeaderBorder;

namespace RPF.Themes.Tests;

/// <summary>Tests the Royale data grid header border, which draws like the Luna one in the colors of the silver color scheme.</summary>
public sealed class RoyaleDataGridHeaderBorderTests
{
    /// <summary>The width of the arranged header.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged header.</summary>
    private const double Height = 24;

    /// <summary>The number of drawings of a header with one addition to its fill.</summary>
    private const int FillAndOne = 2;

    /// <summary>The number of drawings of a pressed header: its fill and two sunken edges.</summary>
    private const int PressedDrawings = 3;

    /// <summary>The bounds of the gripper of the arranged column header.</summary>
    private static readonly Rect ColumnGripper = new(78, 4, 2, 16);

    /// <summary>The bounds of the outline of the tab of the arranged header, before it is moved to the lower edge.</summary>
    private static readonly Rect Tab = new(0.5, 0.5, 79, 2);

    /// <summary>Verifies each state draws in the colors of the theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesUseTheColorsOfTheTheme()
    {
        var rest = DrawingProbe.Draw(new DataGridHeaderBorder(), Width, Height);
        var selected = DrawingProbe.Draw(new DataGridHeaderBorder { IsSelected = true }, Width, Height);
        var hovered = DrawingProbe.Draw(new DataGridHeaderBorder { IsHovered = true }, Width, Height);
        var pressed = DrawingProbe.Draw(new DataGridHeaderBorder { IsPressed = true }, Width, Height);
        var sorted = DrawingProbe.Draw(new DataGridHeaderBorder { SortDirection = ListSortDirection.Descending }, Width, Height);

        await Assert.That(rest.Count).IsEqualTo(FillAndOne);
        await Assert.That(DrawingProbe.FillOf(rest[0])).IsEqualTo(Color.FromRgb(0xF9, 0xFA, 0xFD));
        await Assert.That(DrawingProbe.FillEndOf(rest[0])).IsEqualTo(Color.FromRgb(0xBD, 0xBE, 0xCE));
        await Assert.That(DrawingProbe.BoundsOf(rest[1])).IsEqualTo(ColumnGripper);
        await Assert.That(DrawingProbe.FillOf(selected[0])).IsEqualTo(Color.FromRgb(0xFE, 0xFE, 0xFE));
        await Assert.That(hovered.Count).IsEqualTo(FillAndOne);
        await Assert.That(DrawingProbe.FillOf(hovered[0])).IsEqualTo(Color.FromRgb(0xFE, 0xFE, 0xFE));
        await Assert.That(DrawingProbe.BoundsOf(hovered[1])).IsEqualTo(Tab);
        await Assert.That(DrawingProbe.StrokeOf(hovered[1])).IsEqualTo(Color.FromRgb(0xF8, 0xA9, 0x00));
        await Assert.That(pressed.Count).IsEqualTo(PressedDrawings);
        await Assert.That(DrawingProbe.FillOf(pressed[0])).IsEqualTo(Color.FromRgb(0xB9, 0xB9, 0xC8));
        await Assert.That(DrawingProbe.FillOf(pressed[1])).IsEqualTo(Color.FromRgb(0x80, 0x80, 0x99));
        await Assert.That(sorted.Count).IsEqualTo(PressedDrawings);
        await Assert.That(DrawingProbe.FillOf(sorted[^1])).IsEqualTo(Color.FromRgb(0xAC, 0xA8, 0x99));
    }
}
