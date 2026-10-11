// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the tool bar collection, child handling and band layout of a tool bar tray.</summary>
public sealed class ToolBarTrayTests
{
    /// <summary>The width of the first tool bar in the layout tests.</summary>
    private const double FirstWidth = 50D;

    /// <summary>The height of the first tool bar in the layout tests.</summary>
    private const double FirstHeight = 20D;

    /// <summary>The width of the second tool bar in the layout tests.</summary>
    private const double SecondWidth = 30D;

    /// <summary>The height of the second tool bar in the layout tests.</summary>
    private const double SecondHeight = 40D;

    /// <summary>The space that the layout tests offer the tray.</summary>
    private const double AvailableSize = 1000D;

    /// <summary>The length of two tool bars side by side.</summary>
    private const double CombinedLength = FirstWidth + SecondWidth;

    /// <summary>The length of two tool bars stacked, one above the other.</summary>
    private const double CombinedHeight = FirstHeight + SecondHeight;

    /// <summary>A new tray is horizontal, unlocked, takes the background of the theme and holds no tool bars.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewTrayHasDefaults()
    {
        ToolBarTray tray = new();

        await Assert.That(tray.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(tray.IsLocked).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(tray.Background)).IsEqualTo("#FFEEF5FD");
        await Assert.That(tray.ToolBars.Count).IsEqualTo(0);
    }

    /// <summary>A tool bar added to the tray becomes its child.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddedToolBarBecomesAChildOfTheTray()
    {
        ToolBarTray tray = new();
        ToolBar toolBar = new();

        tray.ToolBars.Add(toolBar);

        await Assert.That(tray.ToolBars.Count).IsEqualTo(1);
        await Assert.That(toolBar.VisualParent).IsSameReferenceAs(tray);
    }

    /// <summary>A tool bar removed from the tray is no longer its child.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RemovedToolBarIsDetachedFromTheTray()
    {
        ToolBarTray tray = new();
        ToolBar toolBar = new();
        tray.ToolBars.Add(toolBar);

        _ = tray.ToolBars.Remove(toolBar);

        await Assert.That(tray.ToolBars.Count).IsEqualTo(0);
        await Assert.That(toolBar.VisualParent).IsNull();
    }

    /// <summary>Clearing the tray detaches every tool bar.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheTrayDetachesEveryToolBar()
    {
        ToolBarTray tray = new();
        ToolBar first = new();
        ToolBar second = new();
        tray.ToolBars.Add(first);
        tray.ToolBars.Add(second);

        tray.ToolBars.Clear();

        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsNull();
    }

    /// <summary>The markup child adder accepts tool bars.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddChildAcceptsToolBars()
    {
        ToolBarTray tray = new();

        ((IAddChild)tray).AddChild(new ToolBar());

        await Assert.That(tray.ToolBars.Count).IsEqualTo(1);
    }

    /// <summary>The markup child adder rejects children that are not tool bars.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddChildRejectsOtherObjects()
    {
        IAddChild tray = new ToolBarTray();

        await Assert.That(() => tray.AddChild("text")).Throws<ArgumentException>();
    }

    /// <summary>The markup text adder rejects text.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddTextIsRejected()
    {
        IAddChild tray = new ToolBarTray();

        await Assert.That(() => tray.AddText("text")).Throws<InvalidOperationException>();
    }

    /// <summary>The lock accessors set and read the lock of a tray.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LockAccessorsSetAndReadTheLock()
    {
        ToolBarTray tray = new();

        ToolBarTray.SetIsLocked(tray, true);

        await Assert.That(tray.IsLocked).IsTrue();
        await Assert.That(ToolBarTray.GetIsLocked(tray)).IsTrue();
    }

    /// <summary>In a horizontal tray, each band is a row and the bands stack vertically.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalTrayStacksBandsVertically()
    {
        ToolBarTray tray = new();
        tray.ToolBars.Add(new ToolBar { Width = FirstWidth, Height = FirstHeight, Band = 0 });
        tray.ToolBars.Add(new ToolBar { Width = SecondWidth, Height = SecondHeight, Band = 1 });

        tray.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(tray.DesiredSize.Width).IsEqualTo(FirstWidth);
        await Assert.That(tray.DesiredSize.Height).IsEqualTo(CombinedHeight);
    }

    /// <summary>Tool bars in the same band sit side by side in a horizontal tray.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ToolBarsInOneBandSitSideBySide()
    {
        ToolBarTray tray = new();
        tray.ToolBars.Add(new ToolBar { Width = FirstWidth, Height = FirstHeight, BandIndex = 0 });
        tray.ToolBars.Add(new ToolBar { Width = SecondWidth, Height = SecondHeight, BandIndex = 1 });

        tray.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(tray.DesiredSize.Width).IsEqualTo(CombinedLength);
        await Assert.That(tray.DesiredSize.Height).IsEqualTo(SecondHeight);
    }

    /// <summary>A vertical tray transposes the band layout.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task VerticalTrayStacksToolBarsDownward()
    {
        ToolBarTray tray = new() { Orientation = Orientation.Vertical };
        tray.ToolBars.Add(new ToolBar { Width = FirstWidth, Height = FirstHeight, BandIndex = 0 });
        tray.ToolBars.Add(new ToolBar { Width = SecondWidth, Height = SecondHeight, BandIndex = 1 });

        tray.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(tray.DesiredSize.Width).IsEqualTo(FirstWidth);
        await Assert.That(tray.DesiredSize.Height).IsEqualTo(CombinedHeight);
    }

    /// <summary>The tray passes its orientation to each tool bar when it measures.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TrayPassesItsOrientationToToolBars()
    {
        ToolBarTray tray = new() { Orientation = Orientation.Vertical };
        ToolBar toolBar = new();
        tray.ToolBars.Add(toolBar);

        tray.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(toolBar.Orientation).IsEqualTo(Orientation.Vertical);
    }
}
