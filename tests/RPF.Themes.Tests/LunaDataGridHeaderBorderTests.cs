// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias luna;

using System.ComponentModel;
using System.Windows.Controls;
using DataGridHeaderBorder = luna::Microsoft.Windows.Themes.DataGridHeaderBorder;
using ThemeColor = luna::Microsoft.Windows.Themes.ThemeColor;

namespace RPF.Themes.Tests;

/// <summary>Tests the Luna data grid header border in its three color schemes.</summary>
public sealed class LunaDataGridHeaderBorderTests
{
    /// <summary>The width of the arranged header.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged header.</summary>
    private const double Height = 24;

    /// <summary>The width of a header too narrow for a gripper.</summary>
    private const double Narrow = 3;

    /// <summary>The number of drawings of a header with one addition to its fill.</summary>
    private const int FillAndOne = 2;

    /// <summary>The number of drawings of a pressed header: its fill and two sunken edges.</summary>
    private const int PressedDrawings = 3;

    /// <summary>A value that is no color scheme.</summary>
    private const int UnknownScheme = 3;

    /// <summary>The bounds of the gripper of the arranged column header.</summary>
    private static readonly Rect ColumnGripper = new(78, 4, 2, 16);

    /// <summary>The bounds of the gripper of the arranged row header, before the header is turned.</summary>
    private static readonly Rect RowGripper = new(0, 4, 2, 72);

    /// <summary>The bounds of the outline of the tab of the arranged header, before it is moved to the lower edge.</summary>
    private static readonly Rect Tab = new(0.5, 0.5, 79, 2);

    /// <summary>The bounds of the sort arrow before it is moved to the far end of the header.</summary>
    private static readonly Rect Arrow = new(0, 0, 10, 5);

    /// <summary>Verifies the color scheme starts blue and refuses values that are no color scheme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColorSchemeStartsBlue()
    {
        var header = new DataGridHeaderBorder();

        await Assert.That(header.ThemeColor).IsEqualTo(ThemeColor.NormalColor);
        await Assert.That(() => header.ThemeColor = (ThemeColor)UnknownScheme).Throws<ArgumentException>();
    }

    /// <summary>Verifies a header at rest is a gradient with a gripper towards the next header, and a selected one is lighter.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RestHasAGripper()
    {
        var blue = DrawingProbe.Draw(new DataGridHeaderBorder(), Width, Height);
        var silver = DrawingProbe.Draw(new DataGridHeaderBorder { ThemeColor = ThemeColor.Metallic }, Width, Height);
        var selected = DrawingProbe.Draw(new DataGridHeaderBorder { IsSelected = true }, Width, Height);
        var row = DrawingProbe.Draw(new DataGridHeaderBorder { Orientation = Orientation.Horizontal }, Width, Height);
        var narrow = DrawingProbe.Draw(new DataGridHeaderBorder(), Narrow, Height);
        var hidden = DrawingProbe.Draw(new DataGridHeaderBorder { SeparatorVisibility = Visibility.Collapsed }, Width, Height);
        var separated = DrawingProbe.Draw(new DataGridHeaderBorder { SeparatorBrush = Brushes.Red }, Width, Height);
        var disabled = DrawingProbe.Draw(new DataGridHeaderBorder { IsHovered = true, IsEnabled = false }, Width, Height);

        await Assert.That(blue.Count).IsEqualTo(FillAndOne);
        await Assert.That(DrawingProbe.BoundsOf(blue[0])).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(DrawingProbe.FillOf(blue[0])).IsEqualTo(Color.FromRgb(0xEB, 0xEA, 0xDB));
        await Assert.That(DrawingProbe.FillEndOf(blue[0])).IsEqualTo(Color.FromRgb(0xCB, 0xC7, 0xB8));
        await Assert.That(DrawingProbe.BoundsOf(blue[1])).IsEqualTo(ColumnGripper);
        await Assert.That(DrawingProbe.FillOf(blue[1])).IsEqualTo(Color.FromRgb(0xC7, 0xC5, 0xB2));
        await Assert.That(DrawingProbe.FillEndOf(blue[1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillOf(silver[0])).IsEqualTo(Color.FromRgb(0xF9, 0xFA, 0xFD));
        await Assert.That(DrawingProbe.FillOf(selected[0])).IsEqualTo(Color.FromRgb(0xFA, 0xF9, 0xF4));
        await Assert.That(selected.Count).IsEqualTo(FillAndOne);
        await Assert.That(DrawingProbe.BoundsOf(row[1])).IsEqualTo(RowGripper);
        await Assert.That(DrawingProbe.FillOf(row[1])).IsEqualTo(Colors.White);
        await Assert.That(narrow.Count).IsEqualTo(1);
        await Assert.That(hidden.Count).IsEqualTo(1);
        await Assert.That(separated[1].Brush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(DrawingProbe.FillOf(disabled[0])).IsEqualTo(Color.FromRgb(0xEB, 0xEA, 0xDB));
    }

    /// <summary>Verifies the pointer adds a tab in the color of the scheme instead of the gripper, and pressing sinks the header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PointerAddsATabAndPressingSinks()
    {
        var hovered = DrawingProbe.Draw(new DataGridHeaderBorder { IsHovered = true }, Width, Height);
        var olive = DrawingProbe.Draw(new DataGridHeaderBorder { IsHovered = true, ThemeColor = ThemeColor.Homestead }, Width, Height);
        var pressed = DrawingProbe.Draw(new DataGridHeaderBorder { IsHovered = true, IsPressed = true }, Width, Height);
        var silverPressed = DrawingProbe.Draw(new DataGridHeaderBorder { IsPressed = true, ThemeColor = ThemeColor.Metallic }, Width, Height);
        var notClickable = DrawingProbe.Draw(new DataGridHeaderBorder { IsPressed = true, IsClickable = false }, Width, Height);

        await Assert.That(hovered.Count).IsEqualTo(FillAndOne);
        await Assert.That(DrawingProbe.FillOf(hovered[0])).IsEqualTo(Color.FromRgb(0xFA, 0xF9, 0xF4));
        await Assert.That(DrawingProbe.BoundsOf(hovered[1])).IsEqualTo(Tab);
        await Assert.That(DrawingProbe.StrokeOf(hovered[1])).IsEqualTo(Color.FromRgb(0xF8, 0xA9, 0x00));
        await Assert.That(DrawingProbe.FillOf(hovered[1])).IsEqualTo(Color.FromRgb(0xFC, 0xE0, 0xA6));
        await Assert.That(DrawingProbe.StrokeOf(olive[1])).IsEqualTo(Color.FromRgb(0xCF, 0x72, 0x25));
        await Assert.That(DrawingProbe.FillOf(olive[1])).IsEqualTo(Color.FromRgb(0xE3, 0x91, 0x4F));
        await Assert.That(pressed.Count).IsEqualTo(PressedDrawings);
        await Assert.That(DrawingProbe.FillOf(pressed[0])).IsEqualTo(Color.FromRgb(0xC1, 0xC2, 0xB8));
        await Assert.That(DrawingProbe.FillOf(pressed[1])).IsEqualTo(Color.FromRgb(0xA5, 0xA5, 0x97));
        await Assert.That(DrawingProbe.BoundsOf(pressed[1])).IsEqualTo(new(0, 0, 1, Height));
        await Assert.That(DrawingProbe.BoundsOf(pressed[^1])).IsEqualTo(new(0, Height - 1, Width, 1));
        await Assert.That(DrawingProbe.FillOf(silverPressed[0])).IsEqualTo(Color.FromRgb(0xB9, 0xB9, 0xC8));
        await Assert.That(DrawingProbe.FillOf(silverPressed[1])).IsEqualTo(Color.FromRgb(0x80, 0x80, 0x99));
        await Assert.That(DrawingProbe.FillOf(notClickable[0])).IsEqualTo(Color.FromRgb(0xEB, 0xEA, 0xDB));
    }

    /// <summary>Verifies a sorted header has an arrow at its far end, and a set background switches to plain border drawing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SortedHasAnArrow()
    {
        var ascending = DrawingProbe.Draw(new DataGridHeaderBorder { SortDirection = ListSortDirection.Ascending }, Width, Height);
        var descending = DrawingProbe.Draw(new DataGridHeaderBorder { SortDirection = ListSortDirection.Descending }, Width, Height);
        var plain = DrawingProbe.Draw(new DataGridHeaderBorder { Background = Brushes.Green }, Width, Height);

        await Assert.That(ascending.Count).IsEqualTo(PressedDrawings);
        await Assert.That(DrawingProbe.FillOf(ascending[^1])).IsEqualTo(Color.FromRgb(0xAC, 0xA8, 0x99));
        await Assert.That(DrawingProbe.BoundsOf(ascending[^1])).IsEqualTo(Arrow);
        await Assert.That(DrawingProbe.BoundsOf(descending[^1])).IsEqualTo(Arrow);
        await Assert.That(plain.Count).IsEqualTo(1);
        await Assert.That(plain[0].Brush).IsSameReferenceAs(Brushes.Green);
    }
}
