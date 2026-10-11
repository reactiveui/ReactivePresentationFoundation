// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks <c>Mouse.GetIntermediatePoints</c>: the history of the dispatched positions and the optional host source.</summary>
[NotInParallel]
public sealed class MouseIntermediatePointsTests
{
    /// <summary>The side of the test elements.</summary>
    private const double Side = 200;

    /// <summary>The coordinate of the first position.</summary>
    private const double First = 10;

    /// <summary>The coordinate of the second position.</summary>
    private const double Second = 20;

    /// <summary>The coordinate of the third position.</summary>
    private const double Third = 30;

    /// <summary>The size of the arrays that receive the positions.</summary>
    private const int Capacity = 4;

    /// <summary>The number of positions in the short arrays.</summary>
    private const int Two = 2;

    /// <summary>The offset of the child inside its parent.</summary>
    private const double ChildOffset = 50;

    /// <summary>The positions that were dispatched come back newest first, and an array that is too short gets the newest ones.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReturnsTheDispatchedPositionsNewestFirst()
    {
        var host = CreateHost();
        host.DispatchPointerMoved(new(First, First));
        host.DispatchPointerMoved(new(Second, Third));
        host.DispatchPointerMoved(new(Third, Third + Second));
        var all = new Point[Capacity];
        var two = new Point[Two];

        var allCount = Mouse.GetIntermediatePoints(host, all);
        var twoCount = Mouse.GetIntermediatePoints(host, two);

        await Assert.That(allCount).IsEqualTo(Capacity - 1);
        await Assert.That(all[0]).IsEqualTo(new(Third, Third + Second));
        await Assert.That(all[1]).IsEqualTo(new(Second, Third));
        await Assert.That(all[2]).IsEqualTo(new(First, First));
        await Assert.That(twoCount).IsEqualTo(Two);
        await Assert.That(two[0]).IsEqualTo(new(Third, Third + Second));
        await Assert.That(two[1]).IsEqualTo(new(Second, Third));
    }

    /// <summary>The positions are relative to the element that is asked for.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionsAreRelativeToTheElement()
    {
        var (host, child) = CreateHostWithChild();
        host.DispatchPointerMoved(new(Second, Second));
        host.DispatchPointerMoved(new(Third, Third));
        var points = new Point[Capacity];

        var count = Mouse.GetIntermediatePoints(child, points);

        await Assert.That(count).IsGreaterThanOrEqualTo(Two);
        await Assert.That(points[0]).IsEqualTo(new(Third - ChildOffset, Third - ChildOffset));
        await Assert.That(points[1]).IsEqualTo(new(Second - ChildOffset, Second - ChildOffset));
    }

    /// <summary>A host source replaces the history, and positions it gives are converted to the element; a source that has nothing leaves the history.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HostSourceSuppliesTheHistory()
    {
        var (host, child) = CreateHostWithChild();
        host.DispatchPointerMoved(new(Third, Third));
        var points = new Point[Capacity];
        HostMouseHistory.Provider = new FixedHistory([new(ChildOffset + First, ChildOffset + Second), new(ChildOffset, ChildOffset)]);
        try
        {
            var count = Mouse.GetIntermediatePoints(child, points);

            await Assert.That(count).IsEqualTo(Two);
            await Assert.That((points[0], points[1])).IsEqualTo((new Point(First, Second), default(Point)));
            HostMouseHistory.Provider = new FixedHistory([]);
            var fallback = Mouse.GetIntermediatePoints(child, points);
            await Assert.That((fallback, points[0])).IsEqualTo((1, new Point(Third - ChildOffset, Third - ChildOffset)));
        }
        finally
        {
            HostMouseHistory.Provider = null;
        }
    }

    /// <summary>An empty array receives nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptyArrayReceivesNothing()
    {
        var host = CreateHost();
        host.DispatchPointerMoved(new(First, First));

        await Assert.That(Mouse.GetIntermediatePoints(host, [])).IsEqualTo(0);
    }

    /// <summary>Creates a laid-out element.</summary>
    /// <returns>The element.</returns>
    private static Canvas CreateHost()
    {
        var host = new Canvas { Width = Side, Height = Side };
        host.Measure(new(Side, Side));
        host.Arrange(new(0, 0, Side, Side));
        return host;
    }

    /// <summary>Creates a laid-out element with a child at an offset.</summary>
    /// <returns>The element and its child.</returns>
    private static (Canvas Host, Border Child) CreateHostWithChild()
    {
        var host = new Canvas { Width = Side, Height = Side };
        var child = new Border { Width = ChildOffset, Height = ChildOffset };
        Canvas.SetLeft(child, ChildOffset);
        Canvas.SetTop(child, ChildOffset);
        _ = host.Children.Add(child);
        host.Measure(new(Side, Side));
        host.Arrange(new(0, 0, Side, Side));
        return (host, child);
    }

    /// <summary>A host source that returns fixed positions.</summary>
    /// <param name="history">The positions, relative to the root.</param>
    private sealed class FixedHistory(Point[] history) : IHostMouseHistory
    {
        /// <inheritdoc/>
        public int GetIntermediatePoints(Visual root, Point[] points)
        {
            history.CopyTo(points, 0);
            return history.Length;
        }
    }
}
#endif
