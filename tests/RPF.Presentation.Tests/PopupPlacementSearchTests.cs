// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the ordered search over point combinations that places a popup, as WPF does, including right to left targets and the nudge onto the screen.</summary>
[NotInParallel]
public sealed class PopupPlacementSearchTests
{
    /// <summary>The square placement target's extent.</summary>
    private const double TargetExtent = 20;

    /// <summary>The desired child width.</summary>
    private const double ChildWidth = 40;

    /// <summary>The desired child height.</summary>
    private const double ChildHeight = 30;

    /// <summary>The height of a child that does not fit on either side of a target in the middle of the work area.</summary>
    private const double TallChildHeight = 150;

    /// <summary>The height the tall child is restricted to: the room above its target, which is more than the room below.</summary>
    private const double TallRestrictedHeight = 95;

    /// <summary>The width of the deterministic work area of the test host.</summary>
    private const double WorkAreaExtent = 200;

    /// <summary>The horizontal origin of the target of the right to left tests.</summary>
    private const double MiddleX = 100;

    /// <summary>The vertical origin of the target of the right to left tests.</summary>
    private const double MiddleY = 50;

    /// <summary>The horizontal offset used to show that offsets follow the flow direction of the target.</summary>
    private const double Offset = 10;

    /// <summary>The edge of the work area the corner tests start from.</summary>
    private const double EdgeStart = 190;

    /// <summary>The tolerance of comparisons of rotated geometry.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The angle of the rotated target, which lines up with no axis of the screen.</summary>
    private const double RotationAngle = 45;

    /// <summary>The horizontal origin of the rotated target.</summary>
    private const double RotatedOriginX = 170;

    /// <summary>The center of the render transform, as a fraction of the extent.</summary>
    private const double Half = 0.5;

    /// <summary>The expected left edge of a popup that is nudged against the right edge of the work area.</summary>
    private const double NudgedX = WorkAreaExtent - ChildWidth;

    /// <summary>The expected left edge of the popup that is not nudged beside a target rotated by 45 degrees: 165.858, rounded to a whole device pixel as the position of every popup is.</summary>
    private const double RotatedFreeX = 166;

    /// <summary>The expected top edge of the popup beside a target rotated by 45 degrees.</summary>
    private const double RotatedY = 10;

    /// <summary>The horizontal origin of the target of the tall child test.</summary>
    private const double TallTargetX = 90;

    /// <summary>The vertical origin of the target of the tall child test.</summary>
    private const double TallTargetY = 95;

    /// <summary>The horizontal origin of the right edge target.</summary>
    private const double RightEdgeX = 180;

    /// <summary>The vertical origin of the right edge target.</summary>
    private const double RightEdgeY = 90;

    /// <summary>The origin of the target of the custom placement tests.</summary>
    private const double CustomTarget = 90;

    /// <summary>The horizontal offset of the custom placement tests.</summary>
    private const double CustomOffsetX = 3;

    /// <summary>The vertical offset of the custom placement tests.</summary>
    private const double CustomOffsetY = 4;

    /// <summary>The third candidate of the custom placement test, which is the first one that fits.</summary>
    private const double CustomFitting = 30;

    /// <summary>The first candidate of the custom placement test, which is below the work area.</summary>
    private const double CustomBelow = 200;

    /// <summary>The second candidate of the custom placement test, which is partly left of the work area.</summary>
    private const double CustomLeft = -100;

    /// <summary>The width the child grows to.</summary>
    private const double GrownWidth = 120;

    /// <summary>The expected left edge of the grown child, nudged against the right edge of the work area.</summary>
    private const double GrownX = WorkAreaExtent - GrownWidth;

    /// <summary>The target of the grown child test sits this far from the left.</summary>
    private const double GrownTargetX = 90;

    /// <summary>The target of the grown child test sits this far from the top.</summary>
    private const double GrownTargetY = 50;

    /// <summary>The expected top edge below the target of the grown child test.</summary>
    private const double GrownY = GrownTargetY + TargetExtent;

    /// <summary>Verifies a target that flows right to left lines the popup up on its right edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftTargetAlignsBottomPlacementOnItsRightEdge()
    {
        var bounds = await ShowAsync(
            new(MiddleX, MiddleY),
            static target => target.FlowDirection = FlowDirection.RightToLeft,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(MiddleX + TargetExtent - ChildWidth, MiddleY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies the horizontal offset is applied in the space of the target, so it moves the other way for a right to left target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalOffsetFollowsTheFlowDirectionOfTheTarget()
    {
        var bounds = await ShowAsync(
            new(MiddleX, MiddleY),
            static target => target.FlowDirection = FlowDirection.RightToLeft,
            static target => new Popup { PlacementTarget = target, HorizontalOffset = Offset, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(MiddleX + TargetExtent - ChildWidth - Offset, MiddleY + TargetExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies bottom placement takes the side that shows more of the popup when neither side shows all of it, then nudges it onto the screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BottomPlacementTakesTheSideThatShowsMoreOfThePopup()
    {
        var bounds = await ShowAsync(
            new(TallTargetX, TallTargetY),
            null,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = TallChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(TallTargetX, 0, ChildWidth, TallRestrictedHeight));
    }

    /// <summary>Verifies right placement at the right edge of the work area drops left of the target and remembers that it did.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightPlacementFlipsLeftOfTheTargetAndRemembersTheDirection()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = new(RightEdgeX, RightEdgeY);
            var popup = new Popup { PlacementTarget = target, Placement = PlacementMode.Right, Child = new Border { Width = ChildWidth, Height = ChildHeight }, IsOpen = true };
            var bounds = factory.Hosts[^1].PopupBounds;
            var property = typeof(Popup).GetProperty("DropOpposite", BindingFlags.Instance | BindingFlags.NonPublic);
            var opposite = (bool)property!.GetValue(popup)!;
            popup.IsOpen = false;
            owner.Close();
            return (bounds, opposite);
        });

        await Assert.That(result.bounds).IsEqualTo(new(RightEdgeX - ChildWidth, RightEdgeY, ChildWidth, ChildHeight));
        await Assert.That(result.opposite).IsTrue();
    }

    /// <summary>Verifies an absolute point near the corner of the work area tries the four corners of the popup in order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsolutePointTriesTheFourCornersOfThePopupInOrder()
    {
        var bounds = await ShowAsync(
            default,
            null,
            static target => new Popup
            {
                PlacementTarget = target,
                Placement = PlacementMode.AbsolutePoint,
                PlacementRectangle = new(EdgeStart, EdgeStart, 0, 0),
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
            });

        await Assert.That(bounds).IsEqualTo(new(EdgeStart - ChildWidth, EdgeStart - ChildHeight, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a popup in an opaque window is nudged along the horizontal axis of the screen even beside a rotated target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpaquePopupIsNudgedBesideARotatedTarget()
    {
        var bounds = await ShowAsync(
            new(RotatedOriginX, 0),
            Rotate,
            static target => new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds.X).IsEqualTo(NudgedX).Within(Tolerance);
        await Assert.That(bounds.Y).IsEqualTo(RotatedY).Within(Tolerance);
    }

    /// <summary>Verifies a transparent popup is not nudged when no axis of the target lines up with an axis of the screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentPopupIsNotNudgedBesideARotatedTarget()
    {
        var bounds = await ShowAsync(
            new(RotatedOriginX, 0),
            Rotate,
            static target => new Popup { PlacementTarget = target, AllowsTransparency = true, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds.X).IsEqualTo(RotatedFreeX).Within(Tolerance);
        await Assert.That(bounds.Y).IsEqualTo(RotatedY).Within(Tolerance);
    }

    /// <summary>Verifies the candidates of a custom placement are tried in order, relative to the target moved by the offsets, and none is slid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomPlacementTakesTheFirstCandidateThatFitsRelativeToTheOffsetTarget()
    {
        var bounds = await ShowAsync(
            new(CustomTarget, CustomTarget),
            null,
            static target => new Popup
            {
                PlacementTarget = target,
                Placement = PlacementMode.Custom,
                HorizontalOffset = CustomOffsetX,
                VerticalOffset = CustomOffsetY,
                CustomPopupPlacementCallback = static (_, _, _) =>
                [
                    new(new(0, CustomBelow), PopupPrimaryAxis.None),
                    new(new(CustomLeft, 0), PopupPrimaryAxis.Horizontal),
                    new(new(CustomFitting, CustomFitting), PopupPrimaryAxis.None),
                ],
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
            });

        await Assert.That(bounds).IsEqualTo(new(CustomTarget + CustomOffsetX + CustomFitting, CustomTarget + CustomOffsetY + CustomFitting, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a custom placement without a callback offers no candidate and leaves the popup at the origin instead of failing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomPlacementWithoutCallbackStaysAtTheOrigin()
    {
        var bounds = await ShowAsync(
            new(CustomTarget, CustomTarget),
            null,
            static target => new Popup { PlacementTarget = target, Placement = PlacementMode.Custom, Child = new Border { Width = ChildWidth, Height = ChildHeight } });

        await Assert.That(bounds).IsEqualTo(new(0, 0, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies the placement rectangle of a popup is empty by default, as in WPF, so a zero rectangle is a real rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlacementRectangleIsEmptyByDefault()
    {
        var popup = new Popup();

        await Assert.That(popup.PlacementRectangle).IsEqualTo(Rect.Empty);
        await Assert.That(popup.PlacementRectangle.IsEmpty).IsTrue();
        await Assert.That(ToolTipService.GetPlacementRectangle(new Border())).IsEqualTo(Rect.Empty);
    }

    /// <summary>Verifies an open popup is placed again when its child grows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenPopupIsPlacedAgainWhenItsChildGrows()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = new(GrownTargetX, GrownTargetY);
            var child = new Border { Width = ChildWidth, Height = ChildHeight };
            var popup = new Popup { PlacementTarget = target, Child = child, IsOpen = true };
            var before = factory.Hosts[^1].PopupBounds;
            child.Width = GrownWidth;
            owner.OwnedWindows[0].UpdateLayout();
            var after = factory.Hosts[^1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return (before, after);
        });

        await Assert.That(result.before).IsEqualTo(new(GrownTargetX, GrownY, ChildWidth, ChildHeight));
        await Assert.That(result.after).IsEqualTo(new(GrownX, GrownY, GrownWidth, ChildHeight));
    }

    /// <summary>Verifies the layout of an open popup settles: placing it does not make its child measure again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutOfAnOpenPopupSettles()
    {
        var passes = await PopupTests.OnUiThread(static _ =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            var child = new MeasureCounter();
            var popup = new Popup { PlacementTarget = target, Child = child, IsOpen = true };
            var surface = owner.OwnedWindows[0];
            surface.UpdateLayout();
            var settled = child.Measures;
            surface.UpdateLayout();
            owner.UpdateLayout();
            surface.UpdateLayout();
            var extra = child.Measures - settled;
            popup.IsOpen = false;
            owner.Close();
            return extra;
        });

        await Assert.That(passes).IsEqualTo(0);
    }

    /// <summary>Turns a target by 45 degrees about its center.</summary>
    /// <param name="target">The target.</param>
    private static void Rotate(Border target)
    {
        target.RenderTransformOrigin = new(Half, Half);
        target.RenderTransform = new RotateTransform(RotationAngle);
    }

    /// <summary>Opens a popup next to a square target and reports where the host placed it.</summary>
    /// <param name="clientOrigin">The position of the client area of the owner.</param>
    /// <param name="configureTarget">Changes the target, or null.</param>
    /// <param name="createPopup">Creates the popup for the target.</param>
    /// <returns>The bounds the host was given.</returns>
    private static Task<Rect> ShowAsync(Point clientOrigin, Action<Border>? configureTarget, Func<Border, Popup> createPopup) =>
        PopupTests.OnUiThread(factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            configureTarget?.Invoke(target);
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = clientOrigin;
            var popup = createPopup(target);
            popup.IsOpen = true;
            var bounds = factory.Hosts[^1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return bounds;
        });

    /// <summary>An element of a fixed size that counts how often it is measured.</summary>
    private sealed class MeasureCounter : FrameworkElement
    {
        /// <summary>Gets the number of measure passes.</summary>
        public int Measures { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return new(Math.Min(ChildWidth, availableSize.Width), Math.Min(ChildHeight, availableSize.Height));
        }
    }
}
