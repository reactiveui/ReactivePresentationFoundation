// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies the map from predefined cursors to the shapes of the cursor-shape protocol.</summary>
public sealed class WaylandCursorMappingTests
{
    /// <summary>The shape number that stands for the hidden pointer.</summary>
    private const uint Hidden = 0;

    /// <summary>The default shape number.</summary>
    private const uint Default = 1;

    /// <summary>The help shape number.</summary>
    private const uint Help = 3;

    /// <summary>The pointer shape number.</summary>
    private const uint Pointer = 4;

    /// <summary>The progress shape number.</summary>
    private const uint Progress = 5;

    /// <summary>The wait shape number.</summary>
    private const uint Wait = 6;

    /// <summary>The crosshair shape number.</summary>
    private const uint Crosshair = 8;

    /// <summary>The text shape number.</summary>
    private const uint Text = 9;

    /// <summary>The move shape number.</summary>
    private const uint Move = 13;

    /// <summary>The not-allowed shape number.</summary>
    private const uint NotAllowed = 15;

    /// <summary>The east resize shape number.</summary>
    private const uint EastResize = 18;

    /// <summary>The north resize shape number.</summary>
    private const uint NorthResize = 19;

    /// <summary>The north-east resize shape number.</summary>
    private const uint NorthEastResize = 20;

    /// <summary>The north-west resize shape number.</summary>
    private const uint NorthWestResize = 21;

    /// <summary>The south resize shape number.</summary>
    private const uint SouthResize = 22;

    /// <summary>The south-east resize shape number.</summary>
    private const uint SouthEastResize = 23;

    /// <summary>The south-west resize shape number.</summary>
    private const uint SouthWestResize = 24;

    /// <summary>The west resize shape number.</summary>
    private const uint WestResize = 25;

    /// <summary>The east-west resize shape number.</summary>
    private const uint EastWestResize = 26;

    /// <summary>The north-south resize shape number.</summary>
    private const uint NorthSouthResize = 27;

    /// <summary>The north-east to south-west resize shape number.</summary>
    private const uint NorthEastSouthWestResize = 28;

    /// <summary>The north-west to south-east resize shape number.</summary>
    private const uint NorthWestSouthEastResize = 29;

    /// <summary>The all-scroll shape number.</summary>
    private const uint AllScroll = 32;

    /// <summary>Gets the cursors with the protocol shape number each maps to.</summary>
    /// <returns>The cursor kinds and their shapes.</returns>
    public static IEnumerable<(CursorType Type, uint Shape)> Cases() =>
    [
        (CursorType.None, Hidden),
        (CursorType.No, NotAllowed),
        (CursorType.Arrow, Default),
        (CursorType.AppStarting, Progress),
        (CursorType.Cross, Crosshair),
        (CursorType.Help, Help),
        (CursorType.IBeam, Text),
        (CursorType.SizeAll, Move),
        (CursorType.SizeNESW, NorthEastSouthWestResize),
        (CursorType.SizeNS, NorthSouthResize),
        (CursorType.SizeNWSE, NorthWestSouthEastResize),
        (CursorType.SizeWE, EastWestResize),
        (CursorType.UpArrow, Default),
        (CursorType.Wait, Wait),
        (CursorType.Hand, Pointer),
        (CursorType.Pen, Crosshair),
        (CursorType.ScrollNS, NorthSouthResize),
        (CursorType.ScrollWE, EastWestResize),
        (CursorType.ScrollAll, AllScroll),
        (CursorType.ScrollN, NorthResize),
        (CursorType.ScrollS, SouthResize),
        (CursorType.ScrollW, WestResize),
        (CursorType.ScrollE, EastResize),
        (CursorType.ScrollNW, NorthWestResize),
        (CursorType.ScrollNE, NorthEastResize),
        (CursorType.ScrollSW, SouthWestResize),
        (CursorType.ScrollSE, SouthEastResize),
        (CursorType.ArrowCD, Progress),
    ];

    /// <summary>Every predefined cursor maps to the documented shape.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <param name="shape">The expected protocol shape.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task EveryCursorMapsToItsShape(CursorType type, uint shape) =>
        await Assert.That(WaylandNativeWindowBackend.ShapeOf(type)).IsEqualTo(shape);

    /// <summary>The map covers every value of the cursor kind.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheCasesCoverEveryCursorKind()
    {
        var covered = new HashSet<CursorType>();
        foreach (var (type, _) in Cases())
        {
            _ = covered.Add(type);
        }

        await Assert.That(covered.Count).IsEqualTo(Enum.GetValues<CursorType>().Length);
    }
}
