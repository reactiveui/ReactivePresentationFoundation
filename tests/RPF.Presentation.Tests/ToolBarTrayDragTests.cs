// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that dragging the thumb of a tool bar moves it inside its band, to another band or to a new band, and resizes its neighbours.</summary>
[NotInParallel]
public sealed class ToolBarTrayDragTests
{
    /// <summary>The name of the grip in the template of a tool bar.</summary>
    private const string ThumbName = "ToolBarThumb";

    /// <summary>The number of buttons in each tool bar.</summary>
    private const int ButtonCount = 3;

    /// <summary>The width of a button.</summary>
    private const double ButtonWidth = 30D;

    /// <summary>The height of a button.</summary>
    private const double ButtonHeight = 20D;

    /// <summary>The space that the tray is given.</summary>
    private const double Room = 1000D;

    /// <summary>A pointer position that lies before the start of the tray.</summary>
    private const double BeforeTheTray = -5D;

    /// <summary>A small pointer position inside the first band.</summary>
    private const double InsideTheFirstBand = 5D;

    /// <summary>A distance that the thumb is dragged for a swap.</summary>
    private const double LongDrag = 100D;

    /// <summary>A distance that the thumb is dragged for a resize.</summary>
    private const double ShortDrag = 10D;

    /// <summary>The distance below the last band of the pointer that creates a new band.</summary>
    private const double BelowTheBands = 5D;

    /// <summary>Dragging the thumb of the second tool bar before the start of the first swaps their places in the band.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingPastThePreviousToolBarSwapsThePlaces()
    {
        var (tray, first, second) = CreateBand();
        tray.DispatchPointerMoved(new(BeforeTheTray, InsideTheFirstBand));

        var args = Drag(second, -LongDrag, 0);

        await Assert.That(args.Handled).IsTrue();
        await Assert.That(second.BandIndex).IsEqualTo(0);
        await Assert.That(first.BandIndex).IsEqualTo(1);
    }

    /// <summary>Dragging the thumb of the first tool bar past the start of the second swaps their places in the band.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingPastTheNextToolBarSwapsThePlaces()
    {
        var (tray, first, second) = CreateBand();
        var secondStart = second.RenderSize.Width + first.RenderSize.Width;
        tray.DispatchPointerMoved(new(secondStart, InsideTheFirstBand));

        _ = Drag(first, LongDrag, 0);

        await Assert.That(first.BandIndex).IsEqualTo(1);
        await Assert.That(second.BandIndex).IsEqualTo(0);
    }

    /// <summary>A locked tray ignores the drag of a thumb.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LockedTrayIgnoresTheDrag()
    {
        var (tray, first, second) = CreateBand();
        tray.IsLocked = true;
        tray.DispatchPointerMoved(new(BeforeTheTray, InsideTheFirstBand));

        var args = Drag(second, -LongDrag, 0);

        await Assert.That(args.Handled).IsFalse();
        await Assert.That(second.BandIndex).IsEqualTo(1);
        await Assert.That(first.BandIndex).IsEqualTo(0);
    }

    /// <summary>A drag below the last band moves the tool bar into a new band.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingBelowTheLastBandCreatesANewBand()
    {
        var (tray, first, second) = CreateBand();
        var thickness = tray.DesiredSize.Height;
        tray.DispatchPointerMoved(new(first.RenderSize.Width, thickness + BelowTheBands));

        _ = Drag(second, 0, ShortDrag);
        tray.Measure(new(Room, Room));

        await Assert.That(second.Band).IsEqualTo(1);
        await Assert.That(second.BandIndex).IsEqualTo(0);
        await Assert.That(first.Band).IsEqualTo(0);
        await Assert.That(tray.DesiredSize.Height).IsEqualTo(thickness + thickness);
    }

    /// <summary>A drag into another band moves the tool bar there and takes it out of its old band.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingIntoAnotherBandMovesTheToolBar()
    {
        var (tray, first, second) = CreateBand();
        second.Band = 1;
        second.BandIndex = 0;
        tray.Measure(new(Room, Room));
        tray.Arrange(new(0, 0, Room, tray.DesiredSize.Height));
        tray.DispatchPointerMoved(new(InsideTheFirstBand, InsideTheFirstBand));

        _ = Drag(second, 0, -ShortDrag);
        tray.Measure(new(Room, Room));

        await Assert.That(second.Band).IsEqualTo(0);
        await Assert.That(first.Band).IsEqualTo(0);
        await Assert.That(second.BandIndex).IsEqualTo(0);
        await Assert.That(first.BandIndex).IsEqualTo(1);
    }

    /// <summary>A small drag of a thumb shrinks the tool bar before it, and dragging it back expands that tool bar again.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SmallDragsShrinkAndExpandThePreviousToolBar()
    {
        var (tray, first, second) = CreateBand();
        var width = first.RenderSize.Width;
        tray.DispatchPointerMoved(new(width + InsideTheFirstBand, InsideTheFirstBand));

        _ = Drag(second, -ShortDrag, 0);
        tray.Measure(new(Room, Room));
        tray.Arrange(new(0, 0, Room, tray.DesiredSize.Height));
        var shrunk = first.RenderSize.Width;
        _ = Drag(second, ShortDrag, 0);

        await Assert.That(shrunk).IsEqualTo(width - ShortDrag);
        await Assert.That(first.Width).IsEqualTo(width);
    }

    /// <summary>In a vertical tray the drag moves along the vertical axis.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task VerticalTrayMovesAlongTheVerticalAxis()
    {
        var (tray, first, second) = CreateBand(Orientation.Vertical);
        tray.DispatchPointerMoved(new(InsideTheFirstBand, BeforeTheTray));

        _ = Drag(second, 0, -LongDrag);

        await Assert.That(second.BandIndex).IsEqualTo(0);
        await Assert.That(first.BandIndex).IsEqualTo(1);
    }

    /// <summary>Creates a tray with two tool bars in one band, measured and arranged.</summary>
    /// <param name="orientation">The orientation of the tray.</param>
    /// <returns>The tray and its two tool bars.</returns>
    private static (ToolBarTray Tray, ToolBar First, ToolBar Second) CreateBand(Orientation orientation = Orientation.Horizontal)
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        ToolBarTray tray = new() { Orientation = orientation };
        var first = CreateToolBar();
        var second = CreateToolBar();
        tray.ToolBars.Add(first);
        tray.ToolBars.Add(second);
        second.BandIndex = 1;
        tray.Measure(new(Room, Room));
        tray.Arrange(new(0, 0, tray.DesiredSize.Width, tray.DesiredSize.Height));
        return (tray, first, second);
    }

    /// <summary>Creates a tool bar of buttons.</summary>
    /// <returns>The tool bar.</returns>
    private static ToolBar CreateToolBar()
    {
        ToolBar toolBar = new();
        for (var index = 0; index < ButtonCount; index++)
        {
            _ = toolBar.Items.Add(new Button { Width = ButtonWidth, Height = ButtonHeight });
        }

        return toolBar;
    }

    /// <summary>Raises the drag of the thumb of a tool bar.</summary>
    /// <param name="toolBar">The tool bar whose thumb is dragged.</param>
    /// <param name="horizontalChange">The horizontal change.</param>
    /// <param name="verticalChange">The vertical change.</param>
    /// <returns>The arguments of the event.</returns>
    private static DragDeltaEventArgs Drag(ToolBar toolBar, double horizontalChange, double verticalChange)
    {
        _ = toolBar.ApplyTemplate();
        var thumb = Aero2ButtonThemeTests.Part<Thumb>(toolBar, ThumbName);
        DragDeltaEventArgs args = new(horizontalChange, verticalChange);
        thumb.RaiseEvent(args);
        return args;
    }
}
