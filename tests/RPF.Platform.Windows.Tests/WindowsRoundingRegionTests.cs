// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the plan of the rounded window region of a <c>WindowChrome</c> and the writer that gives it to a window.</summary>
public sealed class WindowsRoundingRegionTests
{
    /// <summary>The window width of the checks.</summary>
    private const int Width = 800;

    /// <summary>The window height of the checks.</summary>
    private const int Height = 600;

    /// <summary>Half of the window width.</summary>
    private const int HalfWidth = 400;

    /// <summary>Half of the window height.</summary>
    private const int HalfHeight = 300;

    /// <summary>The corner radius of the checks.</summary>
    private const double Radius = 8;

    /// <summary>The radius that becomes <see cref="Radius"/> at a scale of one and a half.</summary>
    private const double SmallRadius = 5;

    /// <summary>The top left radius of the mixed corners.</summary>
    private const int TopLeft = 10;

    /// <summary>The top right radius of the mixed corners.</summary>
    private const int TopRight = 20;

    /// <summary>The bottom right radius of the mixed corners.</summary>
    private const int BottomRight = 30;

    /// <summary>The bottom left radius of the mixed corners.</summary>
    private const int BottomLeft = 40;

    /// <summary>The window handle of the checks.</summary>
    private const nint Window = 42;

    /// <summary>The scale of a display at a hundred and fifty percent.</summary>
    private const double Scale = 1.5;

    /// <summary>The width of the work area of the checks.</summary>
    private const int WorkWidth = 1920;

    /// <summary>The height of the work area of the checks.</summary>
    private const int WorkHeight = 1040;

    /// <summary>The distance by which a maximized window overhangs the work area.</summary>
    private const int Overhang = 8;

    /// <summary>The middle of the small pieces of the writer checks.</summary>
    private const int Middle = 4;

    /// <summary>The far edge of the small pieces of the writer checks.</summary>
    private const int Far = 8;

    /// <summary>The radius of the small pieces of the writer checks.</summary>
    private const int Round = 2;

    /// <summary>The number of pieces of the writer checks.</summary>
    private const int FourPieces = 4;

    /// <summary>The number of unions that four pieces need.</summary>
    private const int ThreeUnions = 3;

    /// <summary>A uniform radius is a single rounded rectangle with the extra pixel of the system on the far edges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformCornersArePlannedAsOnePiece()
    {
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];

        var count = WindowsRoundingRegion.Plan(Width, Height, new(Radius), 1, pieces);

        using (Assert.Multiple())
        {
            await Assert.That(count).IsEqualTo(1);
            await Assert.That(pieces[0]).IsEqualTo(new(0, 0, Width + 1, Height + 1, (int)Radius));
        }
    }

    /// <summary>The radius is scaled to device pixels and rounded up.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiusFollowsTheScale()
    {
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];

        _ = WindowsRoundingRegion.Plan(Width, Height, new(SmallRadius), Scale, pieces);

        await Assert.That(pieces[0].Radius).IsEqualTo((int)Radius);
    }

    /// <summary>A radius of zero is a plain rectangle without the extra pixel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoRadiusIsAPlainRectangle()
    {
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];

        var count = WindowsRoundingRegion.Plan(Width, Height, default, 1, pieces);

        using (Assert.Multiple())
        {
            await Assert.That(count).IsEqualTo(1);
            await Assert.That(pieces[0]).IsEqualTo(new(0, 0, Width, Height, 0));
        }
    }

    /// <summary>Different radii give one piece per corner, each reaching into the middle of the window by its radius.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentCornersArePlannedAsFourPieces()
    {
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];

        var count = WindowsRoundingRegion.Plan(Width, Height, new(TopLeft, TopRight, BottomRight, BottomLeft), 1, pieces);

        using (Assert.Multiple())
        {
            await Assert.That(count).IsEqualTo(WindowsRoundingRegion.MaximumPieces);
            await Assert.That(pieces[0]).IsEqualTo(new(0, 0, HalfWidth + TopLeft + 1, HalfHeight + TopLeft + 1, TopLeft));
            await Assert.That(pieces[1]).IsEqualTo(new(HalfWidth - TopRight, 0, Width + 1, HalfHeight + TopRight + 1, TopRight));
            await Assert.That(pieces[2]).IsEqualTo(new(0, HalfHeight - BottomLeft, HalfWidth + BottomLeft + 1, Height + 1, BottomLeft));
            await Assert.That(pieces[3]).IsEqualTo(new(HalfWidth - BottomRight, HalfHeight - BottomRight, Width + 1, Height + 1, BottomRight));
        }
    }

    /// <summary>A radius larger than half of the shortest side is clamped to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiusIsClampedToHalfTheShortestSide()
    {
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];

        _ = WindowsRoundingRegion.Plan(Width, Height, new(Width), 1, pieces);

        await Assert.That(pieces[0].Radius).IsEqualTo(HalfHeight);
    }

    /// <summary>Corners are uniform when the four radii are the same.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformityComparesAllCorners()
    {
        using (Assert.Multiple())
        {
            await Assert.That(WindowsRoundingRegion.IsUniform(new(Radius))).IsTrue();
            await Assert.That(WindowsRoundingRegion.IsUniform(new(Radius, Radius, Radius, Radius + 1))).IsFalse();
            await Assert.That(WindowsRoundingRegion.IsUniform(new(Radius, Radius + 1, Radius, Radius))).IsFalse();
        }
    }

    /// <summary>A maximized window gets the work area of its monitor, relative to the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximizedWindowGetsTheWorkArea()
    {
        var work = new NativeRect { Left = 0, Top = 0, Right = WorkWidth, Bottom = WorkHeight };

        var piece = WindowsRoundingRegion.Maximized(work, -Overhang, -Overhang);

        await Assert.That(piece).IsEqualTo(new(Overhang, Overhang, WorkWidth + Overhang, WorkHeight + Overhang, 0));
    }

    /// <summary>The writer builds one region for one piece and gives it to the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterAssignsASinglePiece()
    {
        var api = new FakeRegionApi();
        WindowRegionPiece[] pieces = [new(0, 0, Width, Height, (int)Radius)];

        var applied = new WindowsRegionWriter(api).Apply(Window, pieces, redraw: true);

        using (Assert.Multiple())
        {
            await Assert.That(applied).IsTrue();
            await Assert.That(api.Assigned.Count).IsEqualTo(1);
            await Assert.That(api.Assigned[0].Window).IsEqualTo(Window);
            await Assert.That(api.Assigned[0].Redraw).IsTrue();
            await Assert.That(api.Pieces[api.Assigned[0].Region]).IsEqualTo(pieces[0]);
            await Assert.That(api.Alive.Count).IsEqualTo(0);
        }
    }

    /// <summary>The writer unions four pieces and frees every temporary region.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterUnionsFourPiecesAndFreesTheParts()
    {
        var api = new FakeRegionApi();
        WindowRegionPiece[] pieces = [new(0, 0, Middle, Middle, 0), new(Middle, 0, Far, Middle, Round), new(0, Middle, Middle, Far, Round), new(Middle, Middle, Far, Far, Round)];

        var applied = new WindowsRegionWriter(api).Apply(Window, pieces, redraw: false);

        using (Assert.Multiple())
        {
            await Assert.That(pieces.Length).IsEqualTo(FourPieces);
            await Assert.That(applied).IsTrue();
            await Assert.That(api.Unions.Count).IsEqualTo(ThreeUnions);
            await Assert.That(api.Alive.Count).IsEqualTo(0);
            await Assert.That(api.Assigned[0].Region).IsEqualTo(api.Unions[0].Destination);
        }
    }

    /// <summary>When a region cannot be created or the window refuses it, nothing is left allocated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterFreesWhatItCannotHandOver()
    {
        WindowRegionPiece[] pieces = [new(0, 0, Middle, Middle, Round), new(Middle, 0, Far, Middle, Round)];
        var cannotCreate = new FakeRegionApi { CreationsBeforeFailure = 1 };
        var refused = new FakeRegionApi { FailAssignment = true };

        var first = new WindowsRegionWriter(cannotCreate).Apply(Window, pieces, redraw: false);
        var second = new WindowsRegionWriter(refused).Apply(Window, pieces, redraw: false);

        using (Assert.Multiple())
        {
            await Assert.That(first).IsFalse();
            await Assert.That(cannotCreate.Alive.Count).IsEqualTo(0);
            await Assert.That(cannotCreate.Assigned.Count).IsEqualTo(0);
            await Assert.That(second).IsFalse();
            await Assert.That(refused.Alive.Count).IsEqualTo(0);
        }
    }

    /// <summary>Clearing sets the region of the window to none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearRemovesTheRegion()
    {
        var api = new FakeRegionApi();

        var cleared = new WindowsRegionWriter(api).Clear(Window, redraw: true);

        using (Assert.Multiple())
        {
            await Assert.That(cleared).IsTrue();
            await Assert.That(api.Assigned[0]).IsEqualTo((Window, (nint)0, true));
        }
    }
}
