// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the ranking of directional navigation as WPF does it: ranges, perpendicular distance, baselines, transforms and the container modes.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationDirectionalRankingTests
{
    /// <summary>The width of a wide button.</summary>
    private const double WideWidth = 200;

    /// <summary>The width of a narrow button.</summary>
    private const double NarrowWidth = 40;

    /// <summary>The left edge of a button at the right of the wide one.</summary>
    private const double RightEdge = 160;

    /// <summary>The first row below the top row.</summary>
    private const double FirstRow = 40;

    /// <summary>The second row below the top row.</summary>
    private const double SecondRow = 80;

    /// <summary>The third row below the top row.</summary>
    private const double ThirdRow = 120;

    /// <summary>The column of the buttons that are right of the source.</summary>
    private const double Column = 100;

    /// <summary>The left edge of a narrow button in the band of the source.</summary>
    private const double InBandLeft = 120;

    /// <summary>The width of a narrow button in the band of the source.</summary>
    private const double InBandWidth = 20;

    /// <summary>The distance that a render transform moves a button.</summary>
    private const double Shift = 200;

    /// <summary>Clears focus before and after a test, which share the keyboard state of the thread.</summary>
    [Before(Test)]
    [After(Test)]
    public void ClearFocus() => _ = Keyboard.Focus(null);

    /// <summary>ResetBaseLines of WPF: a series of vertical moves keeps the column of the first source, so the second move returns to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalMovesKeepTheColumnOfTheFirstSource()
    {
        var canvas = new Canvas();
        var wide = Place(canvas, 0, 0, WideWidth);
        var narrowRight = Place(canvas, RightEdge, FirstRow, NarrowWidth);
        var narrowLeft = Place(canvas, 0, SecondRow, NarrowWidth);
        var farRight = Place(canvas, RightEdge, ThirdRow, NarrowWidth);
        _ = Arrange(canvas);
        _ = wide.Focus();

        _ = Press(Key.Down);
        var afterFirst = Keyboard.FocusedElement;
        _ = Press(Key.Down);
        var afterSecond = Keyboard.FocusedElement;

        await Assert.That(afterFirst).IsSameReferenceAs(narrowRight);
        await Assert.That(afterSecond).IsSameReferenceAs(narrowLeft);
        await Assert.That(afterSecond).IsNotSameReferenceAs(farRight);
    }

    /// <summary>PredictFocusedElement of WPF: a prediction starts without baselines, so it ranks by the bounds of its own source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APredictionStartsWithoutTheBaselinesOfEarlierMoves()
    {
        var canvas = new Canvas();
        var wide = Place(canvas, 0, 0, WideWidth);
        var narrowRight = Place(canvas, RightEdge, FirstRow, NarrowWidth);
        _ = Place(canvas, 0, SecondRow, NarrowWidth);
        var farRight = Place(canvas, RightEdge, ThirdRow, NarrowWidth);
        _ = Arrange(canvas);
        _ = wide.Focus();
        _ = Press(Key.Down);

        var predicted = narrowRight.PredictFocus(FocusNavigationDirection.Down);

        await Assert.That(predicted).IsSameReferenceAs(farRight);
    }

    /// <summary>GetRectangle of WPF: the bounds are taken through the render transforms to the root, so a moved element ranks where it is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsRankWhereTheirRenderTransformDrawsThem()
    {
        var canvas = new Canvas();
        var source = Place(canvas, 0, 0);
        var moved = Place(canvas, Column, 0);
        moved.RenderTransform = new TranslateTransform(0, Shift);
        var inLine = Place(canvas, Column, Column);
        _ = Arrange(canvas);

        var predicted = source.PredictFocus(FocusNavigationDirection.Right);

        await Assert.That(predicted).IsSameReferenceAs(inLine);
        await Assert.That(predicted).IsNotSameReferenceAs(moved);
    }

    /// <summary>GetDistance of WPF: an element outside the band of the source ranks by the distance of its corner, so it can beat one inside the band that is farther along.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnElementOutsideTheBandCanBeNearerByDistanceThanOneInsideIt()
    {
        var canvas = new Canvas();
        var source = Place(canvas, 0, 0);
        var inBand = Place(canvas, InBandLeft, 0, InBandWidth);
        var outsideBand = Place(canvas, Column, FirstRow);
        _ = Arrange(canvas);

        var predicted = source.PredictFocus(FocusNavigationDirection.Right);

        await Assert.That(predicted).IsSameReferenceAs(outsideBand);
        await Assert.That(predicted).IsNotSameReferenceAs(inBand);
    }

    /// <summary>MoveNext of WPF: tree view navigation takes only the items of a tree view as stops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeViewNavigationTakesOnlyTreeViewItemsAsStops()
    {
        var canvas = new Canvas();
        var first = new TreeViewItem { Width = ButtonWidth, Height = ButtonHeight };
        var between = new Button { Width = ButtonWidth, Height = ButtonHeight };
        var last = new TreeViewItem { Width = ButtonWidth, Height = ButtonHeight };
        Canvas.SetTop(between, FirstRow);
        Canvas.SetTop(last, SecondRow);
        _ = canvas.Children.Add(first);
        _ = canvas.Children.Add(between);
        _ = canvas.Children.Add(last);
        _ = Arrange(canvas);

        var treeView = PredictInTree(first, FocusNavigationDirection.Down, treeViewNavigation: true);
        var plain = PredictInTree(first, FocusNavigationDirection.Down, treeViewNavigation: false);

        await Assert.That(treeView).IsSameReferenceAs(last);
        await Assert.That(plain).IsSameReferenceAs(between);
    }

    /// <summary>MoveNext of WPF: an element inside a container that navigates Once leaves the container with an arrow key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyInAOnceContainerLeavesTheContainer()
    {
        var root = new StackPanel();
        var group = new StackPanel();
        var first = Stack(group);
        _ = Stack(group);
        KeyboardNavigation.SetDirectionalNavigation(group, KeyboardNavigationMode.Once);
        _ = root.Children.Add(group);
        var outside = Stack(root);
        _ = Arrange(root);

        var predicted = first.PredictFocus(FocusNavigationDirection.Down);

        await Assert.That(predicted).IsSameReferenceAs(outside);
    }

    /// <summary>MoveNext of WPF: a container without directional navigation is not entered from outside, the search goes on behind it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANoneContainerIsSkippedFromOutside()
    {
        var root = new StackPanel();
        var outsideAbove = Stack(root);
        var group = new StackPanel();
        _ = Stack(group);
        KeyboardNavigation.SetDirectionalNavigation(group, KeyboardNavigationMode.None);
        _ = root.Children.Add(group);
        var outsideBelow = Stack(root);
        _ = Arrange(root);

        var down = outsideAbove.PredictFocus(FocusNavigationDirection.Down);
        var up = outsideBelow.PredictFocus(FocusNavigationDirection.Up);

        await Assert.That(down).IsSameReferenceAs(outsideBelow);
        await Assert.That(up).IsSameReferenceAs(outsideAbove);
    }

    /// <summary>MoveNext of WPF: a container without directional navigation excludes only its own subtree, so the elements inside still reach each other and the ones outside.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANoneContainerExcludesOnlyItsOwnSubtree()
    {
        var root = new StackPanel();
        var group = new StackPanel();
        var first = Stack(group);
        var second = Stack(group);
        KeyboardNavigation.SetDirectionalNavigation(group, KeyboardNavigationMode.None);
        _ = root.Children.Add(group);
        var outside = Stack(root);
        _ = Arrange(root);

        await Assert.That(first.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(second);
        await Assert.That(second.PredictFocus(FocusNavigationDirection.Down)).IsSameReferenceAs(outside);
    }
}
