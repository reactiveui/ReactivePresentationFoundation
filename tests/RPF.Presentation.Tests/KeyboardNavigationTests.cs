// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies portable WPF-compatible keyboard navigation.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationTests
{
    /// <summary>The negative index selected first.</summary>
    private const int FirstIndex = -2;

    /// <summary>The middle positive index.</summary>
    private const int MiddleIndex = 2;

    /// <summary>The late positive index.</summary>
    private const int LateIndex = 5;

    /// <summary>The directional layout width.</summary>
    private const double LayoutWidth = 240;

    /// <summary>The directional layout height.</summary>
    private const double LayoutHeight = 160;

    /// <summary>The left column offset.</summary>
    private const double LeftColumn = 10;

    /// <summary>The center column offset.</summary>
    private const double CenterColumn = 90;

    /// <summary>The right column offset.</summary>
    private const double RightColumn = 170;

    /// <summary>The top directional row.</summary>
    private const double TopRow = 10;

    /// <summary>The first directional row.</summary>
    private const double FirstRow = 65;

    /// <summary>The second directional row.</summary>
    private const double SecondRow = 120;

    /// <summary>The navigation button width.</summary>
    private const double ButtonWidth = 60;

    /// <summary>The navigation button height.</summary>
    private const double ButtonHeight = 30;

    /// <summary>An undefined navigation direction.</summary>
    private const FocusNavigationDirection InvalidDirection = (FocusNavigationDirection)99;

    /// <summary>Keeps keyboard state on its owner thread across asynchronous assertions.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousContinuationsRetainKeyboardOwnerThread()
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var button = new Button();
        _ = button.Focus();
        await Task.Yield();
        var resumedThread = Environment.CurrentManagedThreadId;
        var focused = Keyboard.FocusedElement;

        await Assert.That(resumedThread).IsEqualTo(ownerThread);
        await Assert.That(focused).IsSameReferenceAs(button);
    }

    /// <summary>Control aliases and framework defaults retain the native dependency-property identities.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ControlAliasesAndContainerDefaultsMatchWpf()
    {
        var control = new Button();
        var reusableView = new UserControl();
        var window = new Window();

        await Assert.That(ReferenceEquals(Control.TabIndexProperty, KeyboardNavigation.TabIndexProperty)).IsTrue();
        await Assert.That(ReferenceEquals(Control.IsTabStopProperty, KeyboardNavigation.IsTabStopProperty)).IsTrue();
        await Assert.That(control.TabIndex).IsEqualTo(int.MaxValue);
        await Assert.That(control.IsTabStop).IsTrue();
        await Assert.That(reusableView.IsTabStop).IsFalse();
        await Assert.That(window.IsTabStop).IsFalse();
        await Assert.That(KeyboardNavigation.GetTabNavigation(window)).IsEqualTo(KeyboardNavigationMode.Cycle);
        await Assert.That(KeyboardNavigation.GetControlTabNavigation(window)).IsEqualTo(KeyboardNavigationMode.Cycle);
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(window)).IsEqualTo(KeyboardNavigationMode.Cycle);
    }

    /// <summary>Negative indices sort before positive indices and a disabled tab stop is skipped.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TabIndexAndIsTabStopSelectStableOrder()
    {
        var root = new StackPanel();
        KeyboardNavigation.SetTabNavigation(root, KeyboardNavigationMode.Cycle);
        var panel = new StackPanel();
        var late = new Button { TabIndex = LateIndex };
        var first = new Button { TabIndex = FirstIndex };
        var skipped = new Button { TabIndex = -1, IsTabStop = false };
        var middle = new Button { TabIndex = MiddleIndex };
        _ = root.Children.Add(panel);
        _ = panel.Children.Add(late);
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(skipped);
        _ = panel.Children.Add(middle);

        try
        {
            _ = late.Focus();
            var moved = late.MoveFocus(new(FocusNavigationDirection.Next));
            var wrappedToFirst = ReferenceEquals(Keyboard.FocusedElement, first);
            moved &= first.MoveFocus(new(FocusNavigationDirection.Next));

            await Assert.That(moved).IsTrue();
            await Assert.That(wrappedToFirst).IsTrue();
            await Assert.That(ReferenceEquals(Keyboard.FocusedElement, middle)).IsTrue();
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>MoveFocus uses its receiver as the origin even when another element owns keyboard focus.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LogicalMovementUsesSuppliedSource()
    {
        var root = new StackPanel();
        var before = new Button();
        var source = new Button();
        var expected = new Button();
        _ = root.Children.Add(before);
        _ = root.Children.Add(source);
        _ = root.Children.Add(expected);

        try
        {
            _ = before.Focus();
            var moved = source.MoveFocus(new(FocusNavigationDirection.Next));

            await Assert.That(moved).IsTrue();
            await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(expected);
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>First and Last restrict their search to the receiver's own subtree.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FirstAndLastStayWithinSourceSubtree()
    {
        var root = new StackPanel();
        var before = new Button();
        var group = new StackPanel();
        var first = new Button();
        var last = new Button();
        var after = new Button();
        _ = root.Children.Add(before);
        _ = root.Children.Add(group);
        _ = root.Children.Add(after);
        _ = group.Children.Add(first);
        _ = group.Children.Add(last);

        try
        {
            _ = before.Focus();
            var movedFirst = group.MoveFocus(new(FocusNavigationDirection.First));
            var firstSelected = ReferenceEquals(Keyboard.FocusedElement, first);
            var movedLast = group.MoveFocus(new(FocusNavigationDirection.Last));

            await Assert.That(movedFirst).IsTrue();
            await Assert.That(firstSelected).IsTrue();
            await Assert.That(movedLast).IsTrue();
            await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(last);
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>Each container mode applies its WPF entry and exit boundary semantics.</summary>
    /// <param name="mode">The navigation mode under test.</param>
    /// <param name="firstEntry">The target expected when entering the group.</param>
    /// <param name="lastExit">The target expected when leaving its last child.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(KeyboardNavigationMode.Continue, "a", "after")]
    [Arguments(KeyboardNavigationMode.Local, "a", "after")]
    [Arguments(KeyboardNavigationMode.Once, "a", "after")]
    [Arguments(KeyboardNavigationMode.Cycle, "a", "a")]
    [Arguments(KeyboardNavigationMode.None, "after", "after")]
    public async Task TabNavigationModesControlGroupEntryAndExit(KeyboardNavigationMode mode, string firstEntry, string lastExit)
    {
        var fixture = CreateGroup(mode);
        try
        {
            _ = fixture.Before.Focus();
            _ = fixture.Before.MoveFocus(new(FocusNavigationDirection.Next));
            var entry = FocusedName(fixture);
            _ = fixture.Last.Focus();
            _ = fixture.Last.MoveFocus(new(FocusNavigationDirection.Next));

            await Assert.That(entry).IsEqualTo(firstEntry);
            await Assert.That(FocusedName(fixture)).IsEqualTo(lastExit);
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>A wrapped Contained request stops at its boundary, matching the native edge contract.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ContainedWrappedRequestStopsAtBoundary()
    {
        var fixture = CreateGroup(KeyboardNavigationMode.Contained);
        try
        {
            _ = fixture.Last.Focus();
            var moved = fixture.Last.MoveFocus(new(FocusNavigationDirection.Next) { Wrapped = true });

            await Assert.That(moved).IsFalse();
            await Assert.That(ReferenceEquals(Keyboard.FocusedElement, fixture.Last)).IsTrue();
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>A Once group re-enters through the descendant remembered during its prior exit.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OnceGroupRemembersActiveDescendant()
    {
        var fixture = CreateGroup(KeyboardNavigationMode.Once);
        try
        {
            _ = fixture.Last.Focus();
            _ = fixture.Last.MoveFocus(new(FocusNavigationDirection.Next));
            _ = fixture.Before.Focus();
            var moved = fixture.Before.MoveFocus(new(FocusNavigationDirection.Next));

            await Assert.That(moved).IsTrue();
            await Assert.That(ReferenceEquals(Keyboard.FocusedElement, fixture.Last)).IsTrue();
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>Every directional prediction uses the receiver without changing focus, while MoveFocus commits the same target.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DirectionalPredictionIsPureAndMovementUsesSameTarget()
    {
        var canvas = new Canvas { Width = LayoutWidth, Height = LayoutHeight };
        var west = AddButton(canvas, LeftColumn, FirstRow);
        var center = AddButton(canvas, CenterColumn, FirstRow);
        var east = AddButton(canvas, RightColumn, FirstRow);
        var north = AddButton(canvas, CenterColumn, TopRow);
        var south = AddButton(canvas, CenterColumn, SecondRow);
        canvas.Measure(new(LayoutWidth, LayoutHeight));
        canvas.Arrange(new(0, 0, LayoutWidth, LayoutHeight));

        try
        {
            _ = west.Focus();
            var predictedRight = center.PredictFocus(FocusNavigationDirection.Right);
            var rightPredictionWasPure = ReferenceEquals(Keyboard.FocusedElement, west);
            var movedRight = center.MoveFocus(new(FocusNavigationDirection.Right));
            var rightSelected = ReferenceEquals(Keyboard.FocusedElement, east);

            _ = center.Focus();
            var predictedLeft = center.PredictFocus(FocusNavigationDirection.Left);
            var leftPredictionWasPure = ReferenceEquals(Keyboard.FocusedElement, center);
            var movedLeft = center.MoveFocus(new(FocusNavigationDirection.Left));
            var leftSelected = ReferenceEquals(Keyboard.FocusedElement, west);

            _ = center.Focus();
            var predictedUp = center.PredictFocus(FocusNavigationDirection.Up);
            var upPredictionWasPure = ReferenceEquals(Keyboard.FocusedElement, center);
            var movedUp = center.MoveFocus(new(FocusNavigationDirection.Up));
            var upSelected = ReferenceEquals(Keyboard.FocusedElement, north);

            _ = center.Focus();
            var predictedDown = center.PredictFocus(FocusNavigationDirection.Down);
            var downPredictionWasPure = ReferenceEquals(Keyboard.FocusedElement, center);
            var movedDown = center.MoveFocus(new(FocusNavigationDirection.Down));
            var downSelected = ReferenceEquals(Keyboard.FocusedElement, south);

            await Assert.That(predictedRight).IsSameReferenceAs(east);
            await Assert.That(rightPredictionWasPure && movedRight && rightSelected).IsTrue();
            await Assert.That(predictedLeft).IsSameReferenceAs(west);
            await Assert.That(leftPredictionWasPure && movedLeft && leftSelected).IsTrue();
            await Assert.That(predictedUp).IsSameReferenceAs(north);
            await Assert.That(upPredictionWasPure && movedUp && upSelected).IsTrue();
            await Assert.That(predictedDown).IsSameReferenceAs(south);
            await Assert.That(downPredictionWasPure && movedDown && downSelected).IsTrue();
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }
    }

    /// <summary>Base input elements retain their native no-navigation behavior and invalid directions are rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task BaseAndInvalidNavigationContractsMatchWpf()
    {
        var element = new UIElement { Focusable = true };

        await Assert.That(element.MoveFocus(new(FocusNavigationDirection.Next))).IsFalse();
        await Assert.That(element.PredictFocus(FocusNavigationDirection.Right)).IsNull();
        await Assert.That(static () => new TraversalRequest(InvalidDirection)).Throws<InvalidEnumArgumentException>();
        await Assert.That(static () => new Button().PredictFocus(FocusNavigationDirection.Next)).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Creates a four-stop navigation fixture.</summary>
    /// <param name="mode">The group mode.</param>
    /// <returns>The fixture.</returns>
    private static GroupFixture CreateGroup(KeyboardNavigationMode mode)
    {
        var root = new StackPanel();
        KeyboardNavigation.SetTabNavigation(root, KeyboardNavigationMode.Cycle);
        var panel = new StackPanel();
        var before = new Button();
        var group = new StackPanel();
        var first = new Button();
        var last = new Button();
        var after = new Button();
        _ = root.Children.Add(panel);
        _ = panel.Children.Add(before);
        _ = panel.Children.Add(group);
        _ = panel.Children.Add(after);
        _ = group.Children.Add(first);
        _ = group.Children.Add(last);
        KeyboardNavigation.SetTabNavigation(group, mode);
        return new(root, before, first, last, after);
    }

    /// <summary>Adds an arranged navigation button to a Canvas.</summary>
    /// <param name="canvas">The owning canvas.</param>
    /// <param name="left">The horizontal offset.</param>
    /// <param name="top">The vertical offset.</param>
    /// <returns>The button.</returns>
    private static Button AddButton(Canvas canvas, double left, double top)
    {
        var button = new Button { Width = ButtonWidth, Height = ButtonHeight };
        Canvas.SetLeft(button, left);
        Canvas.SetTop(button, top);
        _ = canvas.Children.Add(button);
        return button;
    }

    /// <summary>Names the currently focused fixture element.</summary>
    /// <param name="fixture">The navigation fixture.</param>
    /// <returns>The stable element name.</returns>
    private static string FocusedName(GroupFixture fixture)
    {
        if (ReferenceEquals(Keyboard.FocusedElement, fixture.First))
        {
            return "a";
        }

        if (ReferenceEquals(Keyboard.FocusedElement, fixture.Last))
        {
            return "b";
        }

        return ReferenceEquals(Keyboard.FocusedElement, fixture.After) ? "after" : "before";
    }

    /// <summary>Stores one navigation-mode fixture.</summary>
    /// <param name="Root">The root window.</param>
    /// <param name="Before">The target before the group.</param>
    /// <param name="First">The first group target.</param>
    /// <param name="Last">The last group target.</param>
    /// <param name="After">The target after the group.</param>
    private sealed record GroupFixture(StackPanel Root, Button Before, Button First, Button Last, Button After);
}
