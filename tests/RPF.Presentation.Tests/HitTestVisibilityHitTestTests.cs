// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the input hit test passes through an element that is not hit-test visible, and through its children, while the geometric hit test still finds it, as in WPF.</summary>
public sealed class HitTestVisibilityHitTestTests
{
    /// <summary>The size of both elements.</summary>
    private const double Extent = 20;

    /// <summary>A point inside both elements.</summary>
    private static readonly Point Inside = new(5, 5);

    /// <summary>The input hit test finds the element below one that is not hit-test visible; the geometric hit test does not skip it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputHitTestSkipsAnElementThatIsNotHitTestVisible()
    {
        var (root, lower, upper) = Create();
        var visible = root.InputHitTest(Inside);
        upper.IsHitTestVisible = false;
        var hidden = root.InputHitTest(Inside);
        var geometric = VisualTreeHelper.HitTest(root, Inside)?.VisualHit;

        await Assert.That(visible).IsSameReferenceAs(upper);
        await Assert.That(hidden).IsSameReferenceAs(lower);
        await Assert.That(geometric).IsSameReferenceAs(upper);
    }

    /// <summary>The children of an element that is not hit-test visible are skipped with it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItsChildrenAreSkippedWithIt()
    {
        var (root, lower, upper) = Create();
        upper.Child = new Border { Background = Brushes.Green };
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        upper.IsHitTestVisible = false;

        await Assert.That(root.InputHitTest(Inside)).IsSameReferenceAs(lower);
    }

    /// <summary>Creates a laid out root with one element drawn over another.</summary>
    /// <returns>The root, the element below and the element above.</returns>
    private static (Grid Root, Border Lower, Border Upper) Create()
    {
        var root = new Grid();
        var lower = new Border { Background = Brushes.Red };
        var upper = new Border { Background = Brushes.Blue };
        _ = root.Children.Add(lower);
        _ = root.Children.Add(upper);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return (root, lower, upper);
    }
}
