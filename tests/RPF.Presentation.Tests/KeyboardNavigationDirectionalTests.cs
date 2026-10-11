// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies directional focus prediction at the edge of a navigation container, as WPF does for each <see cref="KeyboardNavigationMode"/>.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationDirectionalTests
{
    /// <summary>The extent of the placement target of the popup.</summary>
    private const double TargetExtent = 20;

    /// <summary>The extent of the window that owns the popup.</summary>
    private const double OwnerExtent = 100;

    /// <summary>Verifies without a restriction the prediction leaves the container, in both directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContinueLeavesTheContainer()
    {
        var fixture = new Fixture(KeyboardNavigationMode.Continue);

        await Assert.That(fixture.Last.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.OutsideFirst);
        await Assert.That(fixture.OutsideFirst.PredictFocus(FocusNavigationDirection.Up)).IsSameReferenceAs(fixture.Last);
    }

    /// <summary>Verifies Once and Local treat directional navigation like Continue.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnceAndLocalLeaveTheContainer()
    {
        var once = new Fixture(KeyboardNavigationMode.Once);
        var local = new Fixture(KeyboardNavigationMode.Local);

        await Assert.That(once.Last.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(once.OutsideFirst);
        await Assert.That(local.Last.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(local.OutsideFirst);
    }

    /// <summary>Verifies a contained container returns null at its edges and navigates inside.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainedStopsAtTheEdges()
    {
        var fixture = new Fixture(KeyboardNavigationMode.Contained);

        await Assert.That(fixture.Last.PredictFocus(FocusNavigationDirection.Down)).IsNull();
        await Assert.That(fixture.First.PredictFocus(FocusNavigationDirection.Up)).IsNull();
        await Assert.That(fixture.First.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.Middle);
        await Assert.That(fixture.OutsideFirst.PredictFocus(FocusNavigationDirection.Up)).IsSameReferenceAs(fixture.Last);
    }

    /// <summary>Verifies a cycling container wraps to the opposite edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CycleWrapsInsideTheContainer()
    {
        var fixture = new Fixture(KeyboardNavigationMode.Cycle);

        await Assert.That(fixture.Last.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.First);
        await Assert.That(fixture.First.PredictFocus(FocusNavigationDirection.Up)).IsSameReferenceAs(fixture.Last);
    }

    /// <summary>MoveNext of WPF: a container without directional navigation excludes its own subtree only, so its content navigates inside and out, and is not entered from outside.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneExcludesItsOwnSubtreeOnly()
    {
        var fixture = new Fixture(KeyboardNavigationMode.None);

        await Assert.That(fixture.First.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.Middle);
        await Assert.That(fixture.Last.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.OutsideFirst);
        await Assert.That(fixture.OutsideFirst.PredictFocus(FocusNavigationDirection.Up)).IsNull();
    }

    /// <summary>Verifies the restriction of the nearest container applies when containers are nested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearestRestrictingContainerWins()
    {
        var fixture = new Fixture(KeyboardNavigationMode.Contained);
        KeyboardNavigation.SetDirectionalNavigation(fixture.Root, KeyboardNavigationMode.Cycle);

        await Assert.That(fixture.Last.PredictFocus(FocusNavigationDirection.Down)).IsNull();
        await Assert.That(fixture.OutsideLast.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(fixture.First);
    }

    /// <summary>Verifies the edges of the tree of an open popup end the navigation, where the root of a window would cycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationEndsAtTheEdgesOfAPopup()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Width = OwnerExtent, Height = OwnerExtent, Content = target };
            owner.Show();
            var fixture = new Fixture(KeyboardNavigationMode.Contained);
            var popup = new Popup { PlacementTarget = target, Child = fixture.Root, IsOpen = true };
            var predictions = (
                ContainedEdge: fixture.Last.PredictFocus(FocusNavigationDirection.Down),
                IntoContainer: fixture.OutsideFirst.PredictFocus(FocusNavigationDirection.Up),
                RootEdge: fixture.OutsideLast.PredictFocus(FocusNavigationDirection.Down),
                RootTop: fixture.First.PredictFocus(FocusNavigationDirection.Up));
            popup.IsOpen = false;
            owner.Close();
            return predictions;
        });

        await Assert.That(result.ContainedEdge).IsNull();
        await Assert.That(result.IntoContainer).IsNotNull();
        await Assert.That(result.RootEdge).IsNull();
        await Assert.That(result.RootTop).IsNull();
    }

    /// <summary>Builds an arranged vertical layout of a group of three buttons and a group of two, the first with a directional mode.</summary>
    private sealed class Fixture
    {
        /// <summary>The width of a button.</summary>
        private const double ButtonWidth = 60;

        /// <summary>The height of a button.</summary>
        private const double ButtonHeight = 30;

        /// <summary>The width and height available to the layout.</summary>
        private const double LayoutExtent = 400;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="mode">The directional navigation mode of the first group.</param>
        internal Fixture(KeyboardNavigationMode mode)
        {
            Root = new() { Width = LayoutExtent, Height = LayoutExtent };
            Group = new();
            var outside = new StackPanel();
            First = Add(Group);
            Middle = Add(Group);
            Last = Add(Group);
            OutsideFirst = Add(outside);
            OutsideLast = Add(outside);
            _ = Root.Children.Add(Group);
            _ = Root.Children.Add(outside);
            KeyboardNavigation.SetDirectionalNavigation(Group, mode);
            Root.Measure(new(LayoutExtent, LayoutExtent));
            Root.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        /// <summary>Gets the root of the layout.</summary>
        internal StackPanel Root { get; }

        /// <summary>Gets the group with the directional mode.</summary>
        internal StackPanel Group { get; }

        /// <summary>Gets the first button of the group.</summary>
        internal Button First { get; }

        /// <summary>Gets the middle button of the group.</summary>
        internal Button Middle { get; }

        /// <summary>Gets the last button of the group.</summary>
        internal Button Last { get; }

        /// <summary>Gets the first button below the group.</summary>
        internal Button OutsideFirst { get; }

        /// <summary>Gets the last button below the group.</summary>
        internal Button OutsideLast { get; }

        /// <summary>Adds a button to a panel.</summary>
        /// <param name="panel">The panel.</param>
        /// <returns>The button.</returns>
        private static Button Add(StackPanel panel)
        {
            var button = new Button { Width = ButtonWidth, Height = ButtonHeight };
            _ = panel.Children.Add(button);
            return button;
        }
    }
}
