// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Characterizes callback traversal through nonfinite descendant bounds.</summary>
[TUnit.Core.Executors.STAThreadExecutor]
public sealed class VisualTreeHelperNonfiniteCallbackOracleTests
{
    /// <summary>Checks how child union and clipping affect inner and outer bounds.</summary>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="clipped">Whether the branch has a finite frozen clip.</param>
    /// <param name="reverse">Whether the two infinite children are added in reverse order.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task InfiniteSiblingUnionInNestedBranch(bool geometry, bool clipped, bool reverse)
    {
        const int Extent = 5;
        var branch = new ContainerVisual();
        var first = Draw(new(0, 0, Extent, Extent));
        var second = Draw(new(0, 0, Extent, Extent));
        first.Offset = new(double.PositiveInfinity, 0);
        second.Offset = new(double.PositiveInfinity, 0);
        _ = branch.Children.Add(reverse ? second : first);
        _ = branch.Children.Add(reverse ? first : second);
        if (clipped)
        {
            var clip = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
            clip.Freeze();
            branch.Clip = clip;
        }

        var root = Draw(new(0, 0, Extent, Extent));
        _ = root.Children.Add(branch);
        var direct = FilterAndHitCount(branch, geometry);
        var nested = FilterAndHitCount(root, geometry);
        await Assert.That(direct).IsEqualTo((0, 0));
        await Assert.That(nested).IsEqualTo(clipped || !geometry ? (1, 1) : (0, 0));
    }

    /// <summary>Checks both placement and local-coordinate queries with finite siblings.</summary>
    /// <param name="mode">The source of nonfinite bounds.</param>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="anomalousFirst">Whether the anomalous child is added first.</param>
    /// <param name="direct">Whether to query that child directly.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments("positive", false, false, false)]
    [Arguments("positive", true, false, false)]
    [Arguments("positive", false, true, false)]
    [Arguments("positive", true, true, false)]
    [Arguments("negative", false, false, false)]
    [Arguments("negative", true, false, false)]
    [Arguments("negative", false, true, false)]
    [Arguments("negative", true, true, false)]
    [Arguments("nan", false, false, false)]
    [Arguments("nan", true, false, false)]
    [Arguments("nan", false, true, false)]
    [Arguments("nan", true, true, false)]
    [Arguments("positive", false, false, true)]
    [Arguments("positive", true, false, true)]
    [Arguments("negative", false, false, true)]
    [Arguments("negative", true, false, true)]
    [Arguments("nan", false, false, true)]
    [Arguments("nan", true, false, true)]
    [Arguments("scale", false, false, false)]
    [Arguments("scale", true, false, false)]
    [Arguments("scale", false, true, false)]
    [Arguments("scale", true, true, false)]
    [Arguments("clip", false, false, false)]
    [Arguments("clip", true, false, false)]
    [Arguments("clip", false, true, false)]
    [Arguments("clip", true, true, false)]
    public async Task NonfiniteBoundsCallbackOrder(string mode, bool geometry, bool anomalousFirst, bool direct)
    {
        const int Extent = 5;
        const int Multiplier = -3;
        const int Exponent = 970;
        const double Scale = 1e308;
        const double QueryY = 0.25;
        const double QueryExtent = 0.5;
        var root = Draw(new(0, 0, Extent, Extent));
        var sibling = Draw(new(0, 0, Extent, Extent));
        var rectangle = mode == "clip" ? new Rect(Multiplier * Math.ScaleB(1D, Exponent), 0, double.MaxValue, 1) : new Rect(0, 0, Extent, Extent);
        var child = Draw(rectangle);
        Configure(child, mode, rectangle, Scale);

        _ = root.Children.Add(anomalousFirst ? child : sibling);
        _ = root.Children.Add(anomalousFirst ? sibling : child);
        List<string> callbacks = [];
        VisualTreeHelper.HitTest(
            direct ? child : root,
            visual =>
            {
                callbacks.Add($"{Name(visual, root, sibling)}-filter");
                return HitTestFilterBehavior.Continue;
            },
            result =>
            {
                callbacks.Add($"{Name(result.VisualHit, root, sibling)}-hit");
                return HitTestResultBehavior.Continue;
            },
            geometry ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, QueryY, QueryExtent, QueryExtent))) : new PointHitTestParameters(new Point(1, QueryY)));
        var expected = Expected(mode, geometry, anomalousFirst, direct);
        await Assert.That(string.Join(",", callbacks)).IsEqualTo(expected);
    }

    /// <summary>Counts all filter and result callbacks for a local query.</summary>
    /// <param name="root">The visual to query.</param>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <returns>The callback counts.</returns>
    private static (int Filters, int Hits) FilterAndHitCount(Visual root, bool geometry)
    {
        var filters = 0;
        var hits = 0;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(1, 1, 1, 1)))
            : new PointHitTestParameters(new Point(1, 1));
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Continue;
            },
            _ =>
            {
                hits++;
                return HitTestResultBehavior.Continue;
            },
            parameters);
        return (filters, hits);
    }

    /// <summary>Applies the requested nonfinite-bound scenario.</summary>
    /// <param name="child">The affected visual.</param>
    /// <param name="mode">The scenario.</param>
    /// <param name="rectangle">The clip rectangle.</param>
    /// <param name="scale">The overflow-producing scale.</param>
    private static void Configure(DrawingVisual child, string mode, Rect rectangle, double scale)
    {
        if (mode == "positive")
        {
            child.Offset = new(double.PositiveInfinity, 0);
        }
        else if (mode == "negative")
        {
            child.Offset = new(double.NegativeInfinity, 0);
        }
        else if (mode == "nan")
        {
            child.Offset = new(double.NaN, 0);
        }
        else if (mode == "scale")
        {
            child.Transform = new MatrixTransform(new Matrix(scale, 0, 0, 1, 0, 0));
        }
        else if (mode == "clip")
        {
            child.Clip = new RectangleGeometry(rectangle);
        }
    }

    /// <summary>Returns the recorded WPF callback sequence.</summary>
    /// <param name="mode">The scenario.</param>
    /// <param name="geometry">Whether the query uses geometry.</param>
    /// <param name="anomalousFirst">Whether the anomalous child is added first.</param>
    /// <param name="direct">Whether to query that child directly.</param>
    /// <returns>The callback sequence.</returns>
    private static string Expected(string mode, bool geometry, bool anomalousFirst, bool direct)
    {
        if (direct)
        {
            return "child-filter,child-hit";
        }

        if (geometry && (mode == "negative" || mode == "nan"))
        {
            return string.Empty;
        }

        if (mode == "scale")
        {
            return anomalousFirst
                ? "root-filter,sibling-filter,sibling-hit,child-filter,child-hit,root-hit"
                : "root-filter,child-filter,child-hit,sibling-filter,sibling-hit,root-hit";
        }

        return "root-filter,sibling-filter,sibling-hit,root-hit";
    }

    /// <summary>Names a visual in the recorded callback trace.</summary>
    /// <param name="visual">The visual to name.</param>
    /// <param name="root">The root visual.</param>
    /// <param name="sibling">The finite sibling.</param>
    /// <returns>The visual's name.</returns>
    private static string Name(DependencyObject visual, DrawingVisual root, DrawingVisual sibling)
    {
        if (ReferenceEquals(visual, root))
        {
            return "root";
        }

        return ReferenceEquals(visual, sibling) ? "sibling" : "child";
    }

    /// <summary>Creates a visual containing one filled rectangle.</summary>
    /// <param name="rectangle">The drawing bounds.</param>
    /// <returns>The populated visual.</returns>
    private static DrawingVisual Draw(Rect rectangle)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, rectangle);
        return visual;
    }
}
#endif
