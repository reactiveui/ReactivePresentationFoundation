// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies independent transient tree ownership, rollback and bounded desktop placement.</summary>
[NotInParallel]
public sealed class PopupTests
{
    /// <summary>The square placement target's extent in logical units.</summary>
    private const double TargetExtent = 20;

    /// <summary>The desired child width in logical units.</summary>
    private const double ChildWidth = 40;

    /// <summary>The desired child height in logical units.</summary>
    private const double ChildHeight = 30;

    /// <summary>The replacement child's desired width in logical units.</summary>
    private const double ReplacementWidth = 60;

    /// <summary>The deterministic square desktop work area's extent.</summary>
    private const double WorkAreaExtent = 200;

    /// <summary>The client origin placing the target against the work area's bottom-right edge.</summary>
    private const double EdgeClientOrigin = WorkAreaExtent - TargetExtent;

    /// <summary>The oversized child extent that must be bounded by the work area.</summary>
    private const double OversizedExtent = 500;

    /// <summary>The share of the area of the screen a popup may fill: an oversized square child keeps the width of the screen and takes this share of its height.</summary>
    private const double ScreenAreaShare = 0.75;

    /// <summary>The rightmost bounded X coordinate for the original child.</summary>
    private const double ExpectedFlippedX = WorkAreaExtent - ChildWidth;

    /// <summary>The Y coordinate when bottom placement flips above the edge target.</summary>
    private const double ExpectedFlippedY = EdgeClientOrigin - ChildHeight;

    /// <summary>The horizontal displacement supplied to custom placement.</summary>
    private const double HorizontalDisplacement = 3;

    /// <summary>The vertical displacement supplied to custom placement.</summary>
    private const double VerticalDisplacement = 4;

    /// <summary>The owner-relative target's horizontal origin.</summary>
    private const double OwnerTargetX = 50;

    /// <summary>The owner-relative target's vertical origin.</summary>
    private const double OwnerTargetY = 60;

    /// <summary>The expected horizontal position for absolute and relative placement.</summary>
    private const double ExpectedOwnerAbsoluteX = 53;

    /// <summary>The expected vertical position for absolute and relative placement.</summary>
    private const double ExpectedOwnerAbsoluteY = 64;

    /// <summary>The expected vertical position below the owner-relative target.</summary>
    private const double ExpectedOwnerBottomY = 84;

    /// <summary>The expected vertical position above the owner-relative target.</summary>
    private const double ExpectedOwnerTopY = 34;

    /// <summary>The expected horizontal position left of the owner-relative target.</summary>
    private const double ExpectedOwnerLeftX = 13;

    /// <summary>The expected horizontal position right of the owner-relative target.</summary>
    private const double ExpectedOwnerRightX = 73;

    /// <summary>The expected horizontal position centered on the owner-relative target.</summary>
    private const double ExpectedOwnerCenterX = 43;

    /// <summary>The expected vertical position centered on the owner-relative target.</summary>
    private const double ExpectedOwnerCenterY = 59;

    /// <summary>The custom candidate's retreat above the target in logical units.</summary>
    private const double CustomVerticalRetreat = ChildHeight + TargetExtent;

    /// <summary>The preferred custom candidate's expected screen X coordinate: the callback adds the offset it receives to a target that is moved by the offset already, as in WPF.</summary>
    private const double ExpectedCustomX = EdgeClientOrigin - ChildWidth + HorizontalDisplacement + HorizontalDisplacement;

    /// <summary>The preferred custom candidate's expected screen Y coordinate, with the offset counted twice as for X.</summary>
    private const double ExpectedCustomY = EdgeClientOrigin - CustomVerticalRetreat + VerticalDisplacement + VerticalDisplacement;

    /// <summary>The custom candidate's leftward overflow used to verify horizontal sliding.</summary>
    private const double LeftOverflowDistance = 100;

    /// <summary>The successful open and close notifications across two presentations.</summary>
    private const int ExpectedTransitions = 2;

    /// <summary>The bounded deadline for joining a dispatcher misuse worker.</summary>
    private const int ThreadJoinTimeoutSeconds = 5;

    /// <summary>The bounded deadline for completing an isolated UI scenario.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>Verifies replacement releases old content while close retains a reusable, disconnected child root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReplacementAndCloseRetainReusableRoot()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target };
            owner.Show();
            var first = new Border { Width = ChildWidth, Height = ChildHeight };
            var second = new Border { Width = ReplacementWidth, Height = TargetExtent };
            var context = new object();
            var popup = new Popup { PlacementTarget = target, Child = first, DataContext = context };
            var opened = 0;
            var closed = 0;
            popup.Opened += (_, _) => opened++;
            popup.Closed += (_, _) => closed++;
            popup.IsOpen = true;
            var window = owner.OwnedWindows[0];
            var root = first.VisualParent;
            var independent = root is not null && ReferenceEquals(FindVisualWindow(first), window)
                && popup.VisualChildren.Count == 0 && ReferenceEquals(first.Parent, popup);
            var inherited = ReferenceEquals(first.DataContext, context);
            popup.Child = second;
            var replaced = first.VisualParent is null && ReferenceEquals(second.VisualParent, root)
                && ReferenceEquals(FindVisualWindow(second), window) && ReferenceEquals(second.Parent, popup);
            popup.IsOpen = false;
            var released = ReferenceEquals(second.VisualParent, root) && FindVisualWindow(second) is null
                && owner.OwnedWindows.Count == 0 && factory.Hosts[1].Disposed;
            popup.IsOpen = true;
            owner.Close();
            var rootDisconnected = ReferenceEquals(second.VisualParent, root) && FindVisualWindow(second) is null;
            return (independent, inherited, replaced, released, opened, closed, popup.IsOpen, RootDisconnected: rootDisconnected);
        });
        await Assert.That(result.independent).IsTrue();
        await Assert.That(result.inherited).IsTrue();
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.opened).IsEqualTo(ExpectedTransitions);
        await Assert.That(result.closed).IsEqualTo(ExpectedTransitions);
        await Assert.That(result.IsOpen).IsFalse();
        await Assert.That(result.RootDisconnected).IsTrue();
    }

    /// <summary>
    /// Verifies a child that changes a placement property the moment it joins the surface, as a trigger of its template can, does not
    /// disturb the opening: the surface has no host yet and is placed with the new value when it is shown.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlacementChangedByTheJoiningChildIsUsedWhenTheSurfaceIsShown()
    {
        var result = await OnUiThread(static _ =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target };
            owner.Show();
            var popup = new Popup { PlacementTarget = target, Placement = PlacementMode.Bottom };
            popup.Child = new PlacementChangingChild(popup) { Width = ChildWidth, Height = ChildHeight };
            popup.IsOpen = true;
            var opened = popup.IsOpen && owner.OwnedWindows.Count == 1;
            var placement = popup.Placement;
            popup.IsOpen = false;
            owner.Close();
            return (opened, placement);
        });
        await Assert.That(result.opened).IsTrue();
        await Assert.That(result.placement).IsEqualTo(PlacementMode.Right);
    }

    /// <summary>Verifies the surface takes the size the child settles on when its first measure changes what it asks for, as applying a template can.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildThatResizesWhileItIsMeasuredGivesTheSurfaceItsSettledSize()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target };
            owner.Show();
            var popup = new Popup { PlacementTarget = target, Child = new ResizingChild { Width = ChildWidth, Height = ChildHeight } };
            popup.IsOpen = true;
            var width = factory.Hosts[1].PopupBounds.Width;
            popup.IsOpen = false;
            owner.Close();
            return width;
        });
        await Assert.That(result).IsEqualTo(ReplacementWidth);
    }

    /// <summary>Verifies a host-show exception releases the surface while retaining the disconnected reusable child root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedHostShowLeavesNoOpenStateOrPresentedRoot()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border();
            var owner = new Window { Content = target };
            owner.Show();
            factory.FailNextShow = true;
            var child = new Border { Width = ChildWidth, Height = ChildHeight };
            var popup = new Popup { PlacementTarget = target, Child = child };
            var failed = false;
            try
            {
                popup.IsOpen = true;
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var disposed = factory.Hosts[1].Disposed;
            var owned = owner.OwnedWindows.Count;
            var released = child.VisualParent is not null && FindVisualWindow(child) is null && ReferenceEquals(child.Parent, popup);
            var isOpen = popup.IsOpen;
            popup.IsOpen = true;
            var retry = popup.IsOpen;
            owner.Close();
            return (failed, disposed, owned, released, isOpen, retry);
        });
        await Assert.That(result.failed).IsTrue();
        await Assert.That(result.disposed).IsTrue();
        await Assert.That(result.owned).IsEqualTo(0);
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.isOpen).IsFalse();
        await Assert.That(result.retry).IsTrue();
    }

    /// <summary>Verifies invalid replacement retains the last committed child and its surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentedChildReplacementRollsBackWithoutClosing()
    {
        var result = await OnUiThread(static unusedFactory =>
        {
            var target = new Border();
            var owner = new Window { Content = target };
            owner.Show();
            var child = new Border { Width = TargetExtent, Height = TargetExtent };
            var popup = new Popup { Child = child, PlacementTarget = target, IsOpen = true };
            var failed = false;
            try
            {
                popup.Child = target;
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var retained = ReferenceEquals(popup.Child, child) && ReferenceEquals(FindVisualWindow(child), owner.OwnedWindows[0])
                && ReferenceEquals(child.Parent, popup);
            var targetRetained = ReferenceEquals(FindVisualWindow(target), owner);
            var open = popup.IsOpen;
            owner.Close();
            return (failed, retained, targetRetained, open);
        });
        await Assert.That(result.failed).IsTrue();
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.targetRetained).IsTrue();
        await Assert.That(result.open).IsTrue();
    }

    /// <summary>Verifies bottom placement flips above a target near the work area's bottom edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlacementFlipsAndBoundsOversizedChild()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].ClientOrigin = new(EdgeClientOrigin, EdgeClientOrigin);
            var popup = new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight }, IsOpen = true };
            var flipped = factory.Hosts[1].PopupBounds;
            popup.Child = new Border { Width = OversizedExtent, Height = OversizedExtent };
            popup.HorizontalOffset = double.MaxValue;
            popup.VerticalOffset = -double.MaxValue;
            var bounded = factory.Hosts[1].PopupBounds;
            owner.Close();
            return (flipped, bounded);
        });
        await Assert.That(result.flipped).IsEqualTo(new(ExpectedFlippedX, ExpectedFlippedY, ChildWidth, ChildHeight));
        await Assert.That(result.bounded).IsEqualTo(new(0, 0, WorkAreaExtent, WorkAreaExtent * ScreenAreaShare));
    }

    /// <summary>Verifies owner-relative placement stays unconstrained for a native compositor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerRelativePlacementDefersDesktopConstraintsToCompositor()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].CoordinateSpace = PopupCoordinateSpace.OwnerClient;
            var popup = new Popup
            {
                PlacementTarget = target,
                PlacementRectangle = new(EdgeClientOrigin, EdgeClientOrigin, TargetExtent, TargetExtent),
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                IsOpen = true,
            };
            var bounds = factory.Hosts[1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return bounds;
        });
        await Assert.That(result).IsEqualTo(new(EdgeClientOrigin, WorkAreaExtent, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies the root of the tree an open popup shows has the popup as its logical parent, so an element inside can find its popup.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RootOfAnOpenPopupHasThePopupAsItsLogicalParent()
    {
        var result = await OnUiThread(static _ =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            var child = new Border { Width = ChildWidth, Height = ChildHeight };
            var popup = new Popup { PlacementTarget = target, Child = child, IsOpen = true };
            DependencyObject root = child;
            while (VisualTreeHelper.GetParent(root) is { } parent)
            {
                root = parent;
            }

            var whileOpen = ReferenceEquals(LogicalTreeHelper.GetParent(root), popup);
            var isOwner = ReferenceEquals(root, owner);
            popup.IsOpen = false;
            var afterClose = LogicalTreeHelper.GetParent(root) is null;
            owner.Close();
            return (WhileOpen: whileOpen, IsOwner: isOwner, AfterClose: afterClose);
        });
        await Assert.That(result.WhileOpen).IsTrue();
        await Assert.That(result.IsOwner).IsFalse();
        await Assert.That(result.AfterClose).IsTrue();
    }

    /// <summary>Verifies the empty rectangle, the default of a context menu, stands for the bounds of the placement target.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EmptyPlacementRectangleStandsForTheTarget()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].CoordinateSpace = PopupCoordinateSpace.OwnerClient;
            var plain = new Popup { PlacementTarget = target, Child = new Border { Width = ChildWidth, Height = ChildHeight }, IsOpen = true };
            var expected = factory.Hosts[1].PopupBounds;
            plain.IsOpen = false;
            var popup = new Popup
            {
                PlacementTarget = target,
                PlacementRectangle = Rect.Empty,
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                IsOpen = true,
            };
            var bounds = factory.Hosts[^1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return (Bounds: bounds, Expected: expected);
        });
        await Assert.That(result.Bounds).IsEqualTo(result.Expected);
        await Assert.That(result.Bounds.Width).IsEqualTo(ChildWidth);
    }

    /// <summary>Verifies every non-pointer placement mode produces owner-local coordinates.</summary>
    /// <param name="mode">The placement mode under test.</param>
    /// <param name="expectedX">The expected owner-local horizontal origin.</param>
    /// <param name="expectedY">The expected owner-local vertical origin.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PlacementMode.Absolute, ExpectedOwnerAbsoluteX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.AbsolutePoint, ExpectedOwnerAbsoluteX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.Relative, ExpectedOwnerAbsoluteX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.RelativePoint, ExpectedOwnerAbsoluteX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.Bottom, ExpectedOwnerAbsoluteX, ExpectedOwnerBottomY)]
    [Arguments(PlacementMode.Top, ExpectedOwnerAbsoluteX, ExpectedOwnerTopY)]
    [Arguments(PlacementMode.Left, ExpectedOwnerLeftX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.Right, ExpectedOwnerRightX, ExpectedOwnerAbsoluteY)]
    [Arguments(PlacementMode.Center, ExpectedOwnerCenterX, ExpectedOwnerCenterY)]
    public async Task OwnerRelativePlacementUsesOwnerCoordinates(PlacementMode mode, double expectedX, double expectedY)
    {
        var result = await OnUiThread(factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].CoordinateSpace = PopupCoordinateSpace.OwnerClient;
            var popup = new Popup
            {
                PlacementTarget = target,
                PlacementRectangle = new(OwnerTargetX, OwnerTargetY, TargetExtent, TargetExtent),
                Placement = mode,
                HorizontalOffset = HorizontalDisplacement,
                VerticalOffset = VerticalDisplacement,
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                IsOpen = true,
            };
            var bounds = factory.Hosts[1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return bounds;
        });
        await Assert.That(result).IsEqualTo(new(expectedX, expectedY, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies custom owner-relative placement preserves candidate order and rejects invalid updates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerRelativeCustomPlacementUsesFirstCompositorCandidate()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = TargetExtent, Height = TargetExtent, Content = target };
            owner.Show();
            factory.Hosts[0].CoordinateSpace = PopupCoordinateSpace.OwnerClient;
            CustomPopupPlacementCallback valid = static (_, _, offset) =>
            [
                new(offset, PopupPrimaryAxis.Horizontal),
                new(new(-ChildWidth, -ChildHeight), PopupPrimaryAxis.Vertical),
            ];
            var popup = new Popup
            {
                PlacementTarget = target,
                PlacementRectangle = new(OwnerTargetX, OwnerTargetY, TargetExtent, TargetExtent),
                Placement = PlacementMode.Custom,
                HorizontalOffset = HorizontalDisplacement,
                VerticalOffset = VerticalDisplacement,
                CustomPopupPlacementCallback = valid,
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                IsOpen = true,
            };
            var bounds = factory.Hosts[1].PopupBounds;
            var rejected = false;
            try
            {
                popup.CustomPopupPlacementCallback = static (_, _, _) => [new(new(double.NaN, 0), PopupPrimaryAxis.None)];
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            var retained = ReferenceEquals(popup.CustomPopupPlacementCallback, valid) && factory.Hosts[1].PopupBounds == bounds;
            popup.IsOpen = false;
            owner.Close();
            return (bounds, rejected, retained);
        });
        await Assert.That(result.bounds).IsEqualTo(new(ExpectedOwnerAbsoluteX + HorizontalDisplacement, ExpectedOwnerAbsoluteY + VerticalDisplacement, ChildWidth, ChildHeight));
        await Assert.That(result.rejected).IsTrue();
        await Assert.That(result.retained).IsTrue();
    }

    /// <summary>Verifies outside presses dismiss transient popups while preserving persistent popups.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutsidePointerRespectsStaysOpen()
    {
        var result = await OnUiThread(static unusedFactory =>
        {
            var target = new Border();
            var owner = new Window { Content = target };
            owner.Show();
            var popup = new Popup { PlacementTarget = target, Child = new Border(), StaysOpen = false, IsOpen = true };
            PopupPresentationRuntime.NotifyPointerPressed(owner.OwnedWindows[0], new(0, 0));
            var inside = popup.IsOpen;
            PopupPresentationRuntime.NotifyPointerPressed(owner, new(0, 0));
            var outside = popup.IsOpen;
            popup.StaysOpen = true;
            popup.IsOpen = true;
            PopupPresentationRuntime.NotifyPointerPressed(owner, new(0, 0));
            var persistent = popup.IsOpen;
            owner.Close();
            return (inside, outside, persistent);
        });
        await Assert.That(result.inside).IsTrue();
        await Assert.That(result.outside).IsFalse();
        await Assert.That(result.persistent).IsTrue();
    }

    /// <summary>Verifies closing releases transient keyboard focus and restores the previous element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingRestoresFocusAndDoesNotRetainDetachedChild()
    {
        var result = await OnUiThread(static unusedFactory =>
        {
            var target = new Button();
            var owner = new Window { Content = target };
            owner.Show();
            _ = target.Focus();
            var child = new Button();
            var popup = new Popup { PlacementTarget = target, Child = child, IsOpen = true };
            _ = child.Focus();
            popup.IsOpen = false;
            var restored = ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, target);
            _ = System.Windows.Input.Keyboard.Focus(null);
            popup.IsOpen = true;
            _ = child.Focus();
            popup.IsOpen = false;
            var cleared = System.Windows.Input.Keyboard.FocusedElement is null;
            owner.Close();
            return (restored, cleared);
        });
        await Assert.That(result.restored).IsTrue();
        await Assert.That(result.cleared).IsTrue();
    }

    /// <summary>Verifies custom callbacks receive measured geometry and select the most visible candidate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomPlacementRanksCandidatesAndSuppliesOffsets()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target, Width = TargetExtent, Height = TargetExtent };
            owner.Show();
            factory.Hosts[0].ClientOrigin = new(EdgeClientOrigin, EdgeClientOrigin);
            var measured = default(Size);
            var reference = default(Size);
            var displacement = default(Point);
            var popup = new Popup
            {
                Child = new Border { Width = ChildWidth, Height = ChildHeight },
                PlacementTarget = target,
                Placement = PlacementMode.Custom,
                HorizontalOffset = HorizontalDisplacement,
                VerticalOffset = VerticalDisplacement,
                CustomPopupPlacementCallback = (size, targetSize, offset) =>
                {
                    measured = size;
                    reference = targetSize;
                    displacement = offset;
                    return [new(new(0, TargetExtent), PopupPrimaryAxis.None), new(new(-ChildWidth + offset.X, -CustomVerticalRetreat + offset.Y), PopupPrimaryAxis.None)];
                },
                IsOpen = true,
            };
            var bounds = factory.Hosts[1].PopupBounds;
            popup.IsOpen = false;
            owner.Close();
            return (measured, reference, displacement, bounds);
        });
        await Assert.That(result.measured).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(result.reference).IsEqualTo(new(TargetExtent, TargetExtent));
        await Assert.That(result.displacement).IsEqualTo(new(HorizontalDisplacement, VerticalDisplacement));
        await Assert.That(result.bounds).IsEqualTo(new(ExpectedCustomX, ExpectedCustomY, ChildWidth, ChildHeight));
    }

    /// <summary>Verifies a candidate that does not fit loses to one that does, as in WPF where custom candidates are not slid, and invalid callback changes retain the committed placement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomPlacementPrefersTheCandidateThatFitsAndInvalidCallbackRollsBack()
    {
        var result = await OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target, Width = TargetExtent, Height = TargetExtent };
            owner.Show();
            factory.Hosts[0].ClientOrigin = new(TargetExtent, TargetExtent);
            CustomPopupPlacementCallback valid = static (_, _, _) => [new(new(-LeftOverflowDistance, 0), PopupPrimaryAxis.Horizontal), new(new(TargetExtent, TargetExtent), PopupPrimaryAxis.None)];
            var child = new Border { Width = ChildWidth, Height = ChildHeight };
            var popup = new Popup { Child = child, PlacementTarget = target, Placement = PlacementMode.Custom, CustomPopupPlacementCallback = valid, IsOpen = true };
            var bounds = factory.Hosts[1].PopupBounds;
            var failed = false;
            try
            {
                popup.CustomPopupPlacementCallback = static (_, _, _) => [new(new(double.NaN, 0), PopupPrimaryAxis.None)];
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var retained = ReferenceEquals(popup.CustomPopupPlacementCallback, valid) && popup.IsOpen
                && ReferenceEquals(FindVisualWindow(child), owner.OwnedWindows[0]);
            var unchanged = factory.Hosts[1].PopupBounds == bounds;
            owner.Close();
            return (bounds, failed, retained, unchanged);
        });
        await Assert.That(result.bounds).IsEqualTo(new(TargetExtent + TargetExtent, TargetExtent + TargetExtent, ChildWidth, ChildHeight));
        await Assert.That(result.failed).IsTrue();
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.unchanged).IsTrue();
    }

    /// <summary>Verifies nested transient input preserves ancestor popups and owner deactivation closes the ownership subtree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerDeactivationDismissesNestedTransientSurfaces()
    {
        var result = await OnUiThread(static unusedFactory =>
        {
            var target = new Border();
            var owner = new Window { Content = target };
            owner.Show();
            var child = new Button();
            var parent = new Popup { Child = child, PlacementTarget = target, StaysOpen = false, IsOpen = true };
            var parentWindow = owner.OwnedWindows[0];
            var nested = new Popup { Child = new Button(), PlacementTarget = child, StaysOpen = false, IsOpen = true };
            PopupPresentationRuntime.NotifyPointerPressed(parentWindow.OwnedWindows[0], default);
            var retained = parent.IsOpen && nested.IsOpen;
            PopupPresentationRuntime.NotifyWindowDeactivated(owner);
            var closed = !parent.IsOpen && !nested.IsOpen && owner.OwnedWindows.Count == 0 && child.VisualParent is not null && FindVisualWindow(child) is null;
            owner.Close();
            return (retained, closed);
        });
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>Verifies open state and host input reject use on another dispatcher thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherMisuseCannotOpenOrRouteInput()
    {
        var result = await OnUiThread(static unusedFactory =>
        {
            var popup = new Popup();
            var window = new Window();
            var openRejected = false;
            var inputRejected = false;
            var thread = new Thread(() =>
            {
                try
                {
                    popup.IsOpen = true;
                }
                catch (InvalidOperationException)
                {
                    openRejected = true;
                }

                try
                {
                    PopupPresentationRuntime.NotifyPointerPressed(window, default);
                }
                catch (InvalidOperationException)
                {
                    inputRejected = true;
                }
            }) { IsBackground = true };
            thread.Start();
            if (!thread.Join(TimeSpan.FromSeconds(ThreadJoinTimeoutSeconds)))
            {
                throw new TimeoutException("The dispatcher misuse scenario did not complete.");
            }

            return (openRejected, inputRejected, popup.IsOpen);
        });
        await Assert.That(result.openRejected).IsTrue();
        await Assert.That(result.inputRejected).IsTrue();
        await Assert.That(result.IsOpen).IsFalse();
    }

    /// <summary>Runs a scenario on an isolated dispatcher and restores global runtime state.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    internal static async Task<T> OnUiThread<T>(Func<TestHostFactory, T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication field is missing.");
        var previousApplication = applicationField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                applicationField.SetValue(null, null);
                var factory = new TestHostFactory();
                PresentationRuntime.HostFactory = factory;
                completion.SetResult(scenario(factory));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            applicationField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Finds the actual transient window without assuming a particular internal popup-root type.</summary>
    /// <param name="visual">The presented or retained popup child.</param>
    /// <returns>The containing window, or null when the reusable root is disconnected.</returns>
    private static Window? FindVisualWindow(Visual visual)
    {
        for (var current = visual.VisualParent; current is not null; current = current.VisualParent)
        {
            if (current is Window window)
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>Creates deterministic desktop hosts for ownership and failure tests.</summary>
    internal sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the created host instances.</summary>
        internal List<TestHost> Hosts { get; } = [];

        /// <summary>Gets or sets whether the next host's show operation fails.</summary>
        internal bool FailNextShow { get; set; }

        /// <summary>Creates a desktop host while consuming the requested failure.</summary>
        /// <param name="window">The window being hosted.</param>
        /// <returns>The test desktop host.</returns>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            var host = new TestHost(FailNextShow);
            FailNextShow = false;
            Hosts.Add(host);
            return host;
        }
    }

    /// <summary>Records presentation operations without allocating a native surface.</summary>
    /// <param name="failShow">Whether showing throws a deterministic failure.</param>
    internal sealed class TestHost(bool failShow) : IPopupWindowHost, ITextInputWindowHost
    {
        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets whether the surface stays above other windows.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the popup coordinate space exposed by this host.</summary>
        public PopupCoordinateSpace CoordinateSpace { get; set; }

        /// <summary>Gets or sets the logical screen origin.</summary>
        public Point ClientOrigin { get; set; }

        /// <summary>Gets the deterministic desktop work area.</summary>
        public Rect WorkArea => CoordinateSpace == PopupCoordinateSpace.OwnerClient
            ? throw new InvalidOperationException("Owner-relative hosts do not expose desktop work areas.")
            : new(0, 0, WorkAreaExtent, WorkAreaExtent);

        /// <summary>Gets the monitors the host reports, with their bounds and work areas; when there are none, the host does not know its monitors.</summary>
        internal List<(Rect Bounds, Rect WorkArea)> Monitors { get; } = [];

        /// <summary>Gets or sets the size and hot spot of the mouse cursor the host reports; null when the host does not know the cursor.</summary>
        internal (Size Size, Point HotSpot)? Cursor { get; set; }

        /// <summary>Gets the requested transient rectangle.</summary>
        internal Rect PopupBounds { get; private set; }

        /// <summary>Gets whether disposal released the surface.</summary>
        internal bool Disposed { get; private set; }

        /// <summary>Gets or sets the router that completes a composition when the host is told to reset the input method.</summary>
        internal ImeCompositionRouter? Router { get; set; }

        /// <summary>Gets or sets a callback invoked when input is enabled or disabled.</summary>
        internal Action<bool>? TextInputEnabledCallback { get; set; }

        /// <summary>Gets the calls that text controls made to the input method of the window, in order.</summary>
        internal List<string> TextInputCalls { get; } = [];

        /// <summary>Gets the states and content hints that text controls asked of the input method.</summary>
        internal List<TextInputMode> TextInputModes { get; } = [];

        /// <summary>Gets the caret rectangles that text controls reported.</summary>
        internal List<Rect> CaretRectangles { get; } = [];

        /// <summary>Finds the monitor that holds the top left corner of an area, or else the first one.</summary>
        /// <param name="area">The area.</param>
        /// <param name="monitor">Receives the bounds of the monitor.</param>
        /// <param name="workArea">Receives the work area of the monitor.</param>
        /// <returns>Whether the host has monitors.</returns>
        public bool TryGetMonitor(Rect area, out Rect monitor, out Rect workArea)
        {
            monitor = default;
            workArea = default;
            if (Monitors.Count == 0)
            {
                return false;
            }

            var found = Monitors[0];
            foreach (var candidate in Monitors)
            {
                if (candidate.Bounds.Contains(area.TopLeft))
                {
                    found = candidate;
                    break;
                }
            }

            monitor = found.Bounds;
            workArea = found.WorkArea;
            return true;
        }

        /// <summary>Reports the cursor of the test.</summary>
        /// <param name="size">Receives the size of the cursor.</param>
        /// <param name="hotSpot">Receives the hot spot of the cursor.</param>
        /// <returns>Whether the test gave the host a cursor.</returns>
        public bool TryGetCursorSize(out Size size, out Point hotSpot)
        {
            size = Cursor?.Size ?? default;
            hotSpot = Cursor?.HotSpot ?? default;
            return Cursor is not null;
        }

        /// <summary>Opens the surface or throws the requested test failure.</summary>
        public void Show()
        {
            if (failShow)
            {
                throw new InvalidOperationException("The test host rejected its show operation.");
            }

            IsOpen = true;
        }

        /// <summary>Records the requested geometry and screen origin.</summary>
        /// <param name="bounds">The transient screen rectangle.</param>
        /// <param name="activate">Whether activation is requested.</param>
        public void ConfigurePopup(Rect bounds, bool activate)
        {
            PopupBounds = bounds;
            ClientOrigin = new(bounds.X, bounds.Y);
        }

        /// <summary>Records that the input method was enabled or disabled.</summary>
        /// <param name="enabled">Whether the input method is enabled.</param>
        /// <param name="purpose">The kind of text.</param>
        public void SetTextInputEnabled(bool enabled, TextInputPurpose purpose)
        {
            TextInputCalls.Add($"enabled:{enabled}:{purpose}");
            TextInputEnabledCallback?.Invoke(enabled);
        }

        /// <summary>Records the caret rectangle.</summary>
        /// <param name="caret">The caret rectangle.</param>
        public void SetTextInputCursorRectangle(Rect caret) => CaretRectangles.Add(caret);

        /// <summary>Records the surrounding text.</summary>
        /// <param name="text">The text.</param>
        /// <param name="cursor">The caret index.</param>
        /// <param name="anchor">The anchor index.</param>
        public void SetTextInputSurroundingText(string text, int cursor, int anchor) => TextInputCalls.Add($"surrounding:{text}:{cursor}:{anchor}");

        /// <summary>Records the state and the content hints.</summary>
        /// <param name="mode">The state and the hints.</param>
        public void SetTextInputMode(TextInputMode mode) => TextInputModes.Add(mode);

        /// <summary>Records the reset and completes the composition of the router, as the window of a platform does.</summary>
        public void ResetTextInput()
        {
            TextInputCalls.Add("reset");
            Router?.Complete();
        }

        /// <summary>Pumps the deterministic surface.</summary>
        public void Pump()
        {
        }

        /// <summary>Invalidates the deterministic surface.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Releases the surface.</summary>
        public void Dispose()
        {
            IsOpen = false;
            Disposed = true;
        }
    }

    /// <summary>Takes another width the first time it is measured.</summary>
    private sealed class ResizingChild : Border
    {
        /// <summary>Whether the width was changed.</summary>
        private bool _resized;

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            if (!_resized)
            {
                _resized = true;
                Width = ReplacementWidth;
            }

            return base.MeasureOverride(constraint);
        }
    }

    /// <summary>Changes the placement of its popup when it joins a visual tree.</summary>
    /// <param name="popup">The popup that presents the child.</param>
    private sealed class PlacementChangingChild(Popup popup) : Border
    {
        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (VisualTreeHelper.GetParent(this) is null)
            {
                return;
            }

            popup.Placement = PlacementMode.Right;
        }
    }
}
