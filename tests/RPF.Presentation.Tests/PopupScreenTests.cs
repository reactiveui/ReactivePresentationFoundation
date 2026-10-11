// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the screen a popup is placed on: the monitor of its target, the restriction of its size, the pixel rounding of its position, the cursor of mouse
/// placement, the treatment of mouse placement as bottom, the render transform of its child, the transform it sits under, and its custom placement callback.
/// </summary>
[NotInParallel]
public sealed class PopupScreenTests
{
    /// <summary>The extent of the monitors and of the work area of the test host.</summary>
    private const double MonitorExtent = 200;

    /// <summary>The height the work area of the first monitor loses to a panel.</summary>
    private const double PanelHeight = 20;

    /// <summary>The side of the placement target.</summary>
    private const double TargetExtent = 20;

    /// <summary>The width of the child.</summary>
    private const double ChildWidth = 40;

    /// <summary>The height of the child.</summary>
    private const double ChildHeight = 30;

    /// <summary>The left edge of the target on the second monitor.</summary>
    private const double SecondTargetX = 380;

    /// <summary>The top edge of the target on the second monitor.</summary>
    private const double SecondTargetY = 90;

    /// <summary>The right edge of the second monitor.</summary>
    private const double SecondRight = 400;

    /// <summary>The top edge of the target that is low on the first monitor.</summary>
    private const double LowTargetY = 140;

    /// <summary>The left edge of the target that is low on the first monitor.</summary>
    private const double LowTargetX = 90;

    /// <summary>The width of a child that is wider than the screen.</summary>
    private const double WideWidth = 300;

    /// <summary>The height of a child that is as high as the screen.</summary>
    private const double FullHeight = 200;

    /// <summary>The share of the area of the screen a popup may fill, applied to a child as wide as the screen.</summary>
    private const double ThreeQuarterHeight = 150;

    /// <summary>The horizontal position of the pointer.</summary>
    private const double PointerX = 30;

    /// <summary>The vertical position of the pointer.</summary>
    private const double PointerY = 40;

    /// <summary>The side of the cursor of the host.</summary>
    private const double CursorExtent = 32;

    /// <summary>The horizontal hot spot of the cursor of the host.</summary>
    private const double HotSpotX = 4;

    /// <summary>The vertical hot spot of the cursor of the host.</summary>
    private const double HotSpotY = 6;

    /// <summary>The side of the cursor that is assumed when the host does not know it.</summary>
    private const double DefaultCursorExtent = 16;

    /// <summary>The origin of the client area that needs rounding, horizontally.</summary>
    private const double FractionalX = 10.4;

    /// <summary>The origin of the client area that needs rounding, vertically.</summary>
    private const double FractionalY = 20.6;

    /// <summary>The rounded form of <see cref="FractionalX"/>.</summary>
    private const double RoundedX = 10;

    /// <summary>The rounded form of <see cref="FractionalY"/>.</summary>
    private const double RoundedY = 21;

    /// <summary>The middle of the work area, where a target has room on every side.</summary>
    private const double MiddleX = 100;

    /// <summary>The vertical middle of the work area.</summary>
    private const double MiddleY = 50;

    /// <summary>The distance the render transform of the child moves it.</summary>
    private const double RenderShift = 10;

    /// <summary>The scale of the transform the popup sits under.</summary>
    private const double Scale = 2;

    /// <summary>The first custom position.</summary>
    private const double CustomX = 50;

    /// <summary>The second custom position.</summary>
    private const double CustomY = 60;

    /// <summary>The height the popup is limited to by the room above a target in the middle of the screen.</summary>
    private const double RoomAbove = 95;

    /// <summary>The top edge of the target in the middle of the screen.</summary>
    private const double MiddleTargetY = 95;

    /// <summary>The margin above and below the rectangle of the cursor.</summary>
    private const double Margin = 1;

    /// <summary>The name of the property that makes mouse placement drop below the target.</summary>
    private const string TreatAsBottomName = "TreatMousePlacementAsBottom";

    /// <summary>Verifies a target on the second monitor keeps the popup on that monitor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupStaysOnTheMonitorOfItsTarget()
    {
        var bounds = await ShowAsync(
            new(SecondTargetX, SecondTargetY),
            AddMonitors,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(SecondRight - ChildWidth, SecondTargetY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a tool tip stays off the task bar of the monitor of its target and drops above the target instead.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToolTipStaysInTheWorkAreaOfTheMonitor()
    {
        var bounds = await ShowAsync(
            new(LowTargetX, LowTargetY),
            AddMonitors,
            static target => new Popup { PlacementTarget = target, Child = new ToolTip { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(LowTargetX, LowTargetY - ChildHeight, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a popup that is no menu or tool tip may use the whole monitor, which includes the area of the panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherPopupsUseTheWholeMonitor()
    {
        var bounds = await ShowAsync(
            new(LowTargetX, LowTargetY),
            AddMonitors,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(LowTargetX, LowTargetY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a child wider than the screen is held to the width of the screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthIsRestrictedToTheScreen()
    {
        var bounds = await ShowAsync(
            default,
            null,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = WideWidth, Height = ChildHeight } });

        await Assert.That(bounds.Width).IsEqualTo(MonitorExtent);
    }

    /// <summary>Verifies a child as large as the screen is held to three quarters of the area of the screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AreaIsRestrictedToThreeQuartersOfTheScreen()
    {
        var bounds = await ShowAsync(
            default,
            null,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = MonitorExtent, Height = FullHeight } });

        await Assert.That(bounds.Size).IsEqualTo(new(MonitorExtent, ThreeQuarterHeight));
    }

    /// <summary>Verifies a tall child is held to the room beside the target, so it does not cover the target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeightIsRestrictedToTheRoomBesideTheTarget()
    {
        var bounds = await ShowAsync(
            new(MiddleX, MiddleTargetY),
            null,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = FullHeight } });

        await Assert.That(bounds.Height).IsEqualTo(RoomAbove);
    }

    /// <summary>Verifies the position of the surface is a whole number of device pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionIsRoundedToDevicePixels()
    {
        var bounds = await ShowAsync(
            new(FractionalX, FractionalY - TargetExtent),
            null,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds.Location).IsEqualTo(new(RoundedX, RoundedY));
    }

    /// <summary>Verifies mouse placement spans the cursor the host reports, from its hot spot, with a unit of margin above and below.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MousePlacementUsesTheSizeOfTheCursor()
    {
        var bounds = await ShowMouseAsync(PlacementMode.Mouse, (new Size(CursorExtent, CursorExtent), new Point(HotSpotX, HotSpotY)), asBottom: false);

        // The rectangle of the cursor is 28 by 28 units from one unit above the pointer.
        await Assert.That(bounds.Location).IsEqualTo(new(PointerX, PointerY - 1 + (CursorExtent - HotSpotY) + Margin + Margin));
    }

    /// <summary>Verifies mouse placement takes a cursor of sixteen units without a hot spot when the host does not know the cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MousePlacementAssumesACursorWhenTheHostDoesNotKnowIt()
    {
        var bounds = await ShowMouseAsync(PlacementMode.Mouse, null, asBottom: false);

        await Assert.That(bounds.Location).IsEqualTo(new(PointerX, PointerY - 1 + DefaultCursorExtent + Margin + Margin));
    }

    /// <summary>Verifies mouse point placement lines the popup up with the pointer itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MousePointPlacementUsesThePointer()
    {
        var bounds = await ShowMouseAsync(PlacementMode.MousePoint, null, asBottom: false);

        await Assert.That(bounds.Location).IsEqualTo(new(PointerX, PointerY));
    }

    /// <summary>Verifies mouse placement that is treated as bottom placement drops below the target and ignores the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MousePlacementTreatedAsBottomDropsBelowTheTarget()
    {
        var bounds = await ShowMouseAsync(PlacementMode.Mouse, null, asBottom: true);

        await Assert.That(bounds.Location).IsEqualTo(new(0, TargetExtent));
    }

    /// <summary>Verifies mouse point placement that is treated as bottom placement drops below the target too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MousePointPlacementTreatedAsBottomDropsBelowTheTarget()
    {
        var bounds = await ShowMouseAsync(PlacementMode.MousePoint, null, asBottom: true);

        await Assert.That(bounds.Location).IsEqualTo(new(0, TargetExtent));
    }

    /// <summary>Verifies a render transform of the child moves the surface the other way, so the corner of the child that is drawn lines up with the target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderTransformOfTheChildMovesTheSurface()
    {
        var bounds = await ShowAsync(
            new(MiddleX, MiddleY),
            null,
            static target => new Popup
            {
                PlacementTarget = target,
                Child = new Border { Width = ChildWidth, Height = ChildHeight, RenderTransform = new TranslateTransform(RenderShift, 0) },
            });

        await Assert.That(bounds).IsEqualTo(new(MiddleX - RenderShift, MiddleY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a popup that sits under a scale shows its child at that scale, in an opaque surface as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupUnderAScaleShowsItsChildScaled()
    {
        var bounds = await ShowAsync(
            new(MiddleX, MiddleY),
            null,
            static target => new Popup
            {
                PlacementTarget = target,
                LayoutTransform = new ScaleTransform(Scale, Scale),
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
            });

        await Assert.That(bounds.Size).IsEqualTo(new(ChildWidth * Scale, ChildHeight * Scale));
    }

    /// <summary>Verifies a custom placement without a callback keeps the position the surface had.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheCallbackKeepsThePreviousPosition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = default;
            var popup = new Popup
            {
                PlacementTarget = target,
                Placement = PlacementMode.Custom,
                CustomPopupPlacementCallback = static (_, _, _) => [new(new(CustomX, CustomY), PopupPrimaryAxis.None)],
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                IsOpen = true,
            };
            var first = factory.Hosts[^1].PopupBounds.Location;
            popup.CustomPopupPlacementCallback = null;
            var second = factory.Hosts[^1].PopupBounds.Location;
            popup.IsOpen = false;
            owner.Close();
            return (first, second);
        });

        await Assert.That(result.first).IsEqualTo(new(CustomX, CustomY));
        await Assert.That(result.second).IsEqualTo(result.first);
    }

    /// <summary>Verifies a custom placement callback that closes the popup ends the placement without opening the surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackThatClosesThePopupEndsThePlacement()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            Popup? popup = null;
            popup = new Popup
            {
                PlacementTarget = target,
                Placement = PlacementMode.Custom,
                CustomPopupPlacementCallback = (_, _, _) =>
                {
                    popup!.IsOpen = false;
                    return [new(new(CustomX, CustomY), PopupPrimaryAxis.None)];
                },
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
            };
            popup.IsOpen = true;
            var hosts = factory.Hosts.Count;
            var open = popup.IsOpen;
            owner.Close();
            return (open, hosts);
        });

        await Assert.That(result.open).IsFalse();
    }

    /// <summary>Verifies the menu drop alignment of the platform makes a popup drop right aligned with its target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuDropAlignmentAlignsThePopupOnTheRightEdgeOfTheTarget()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var source = new FakeMetricsSource { [SystemMetric.MenuDropAlignment] = 1 };
            var previous = PresentationRuntime.SystemMetricsSource;
            try
            {
                PresentationRuntime.SystemMetricsSource = source;
                var aligned = SystemParameters.MenuDropAlignment;
                var target = new Border { Width = TargetExtent, Height = TargetExtent };
                var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
                owner.Show();
                factory.Hosts[0].ClientOrigin = new(MiddleX, MiddleY);
                var popup = new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight }, IsOpen = true };
                var bounds = factory.Hosts[^1].PopupBounds;
                popup.IsOpen = false;
                owner.Close();
                return (aligned, bounds);
            }
            finally
            {
                PresentationRuntime.SystemMetricsSource = previous;
            }
        });

        await Assert.That(result.aligned).IsTrue();
        await Assert.That(result.bounds).IsEqualTo(new(MiddleX + TargetExtent - ChildWidth, MiddleY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies the menu drop alignment is off when the platform does not report it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuDropAlignmentIsOffWithoutASetting()
    {
        var previous = PresentationRuntime.SystemMetricsSource;
        bool aligned;
        try
        {
            PresentationRuntime.SystemMetricsSource = new FakeMetricsSource();
            aligned = SystemParameters.MenuDropAlignment;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = previous;
        }

        await Assert.That(aligned).IsFalse();
    }

    /// <summary>Gives a host two monitors side by side, the first of which loses a strip of its bottom edge to a panel.</summary>
    /// <param name="host">The host.</param>
    private static void AddMonitors(PopupTests.TestHost host)
    {
        host.Monitors.Add((new(0, 0, MonitorExtent, MonitorExtent), new(0, 0, MonitorExtent, MonitorExtent - PanelHeight)));
        host.Monitors.Add((new(MonitorExtent, 0, MonitorExtent, MonitorExtent), new(MonitorExtent, 0, MonitorExtent, MonitorExtent)));
    }

    /// <summary>Shows a popup with a mouse placement and reports where the surface went.</summary>
    /// <param name="mode">Mouse or mouse point placement.</param>
    /// <param name="cursor">The cursor the host reports, or null when it does not know one.</param>
    /// <param name="asBottom">Whether the popup treats the placement as bottom placement.</param>
    /// <returns>The bounds of the surface.</returns>
    private static Task<Rect> ShowMouseAsync(PlacementMode mode, (Size Size, Point HotSpot)? cursor, bool asBottom) =>
        PopupTests.OnUiThread(factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = default;
            factory.Hosts[0].Cursor = cursor;
            PopupPresentationRuntime.NotifyPointerPressed(owner, new(PointerX, PointerY));
            var popup = new Popup { PlacementTarget = target, Placement = mode, Child = new Border { Width = ChildWidth, Height = ChildHeight } };
            if (asBottom)
            {
                typeof(Popup).GetProperty(TreatAsBottomName, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(popup, true);
            }

            popup.IsOpen = true;
            var bounds = factory.Hosts[^1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return bounds;
        });

    /// <summary>Shows a popup on a target of a window and reports where the surface went.</summary>
    /// <param name="clientOrigin">The position of the client area of the window.</param>
    /// <param name="configureHost">Prepares the host of the window, or null for none.</param>
    /// <param name="createPopup">Creates the popup for the target.</param>
    /// <returns>The bounds of the surface.</returns>
    private static Task<Rect> ShowAsync(Point clientOrigin, Action<PopupTests.TestHost>? configureHost, Func<Border, Popup> createPopup) =>
        PopupTests.OnUiThread(factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = clientOrigin;
            configureHost?.Invoke(factory.Hosts[0]);
            var popup = createPopup(target);
            popup.IsOpen = true;
            var bounds = factory.Hosts[^1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return bounds;
        });
}
