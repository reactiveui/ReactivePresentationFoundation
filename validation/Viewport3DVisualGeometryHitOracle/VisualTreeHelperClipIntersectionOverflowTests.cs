// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks how finite clipped bounds behave when intersection arithmetic overflows.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperClipIntersectionOverflowTests
{
    /// <summary>Null clip transforms and supported-resource fallbacks retain root traversal.</summary>
    /// <param name="translated">Whether the frozen clip uses an unsupported translation.</param>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FrozenClipTransformVariantsReachRoot(bool translated, bool geometry)
    {
        const int Translation = 20;
        const int Extent = 30;
        const int ClipExtent = 2;
        const double QueryExtent = 0.5;
        var clip = new RectangleGeometry(new Rect(0, 0, ClipExtent, ClipExtent));
        if (translated)
        {
            var transform = new TranslateTransform(Translation, 0);
            transform.Freeze();
            clip.Transform = transform;
        }
        else
        {
            clip.Transform = null!;
        }

        clip.Freeze();
        var child = new DrawingVisual { Clip = clip };
        using (var context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(child);
        var filters = new List<DependencyObject>();
        var queryX = translated ? Translation + 1 : 1;
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(queryX, 1, QueryExtent, QueryExtent)))
            : new PointHitTestParameters(new Point(queryX, 1));
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Continue,
            parameters);

        await Assert.That(clip.IsFrozen).IsTrue();
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
    }

    /// <summary>Records traversal where finite rectangles produce an infinite intersection width.</summary>
    /// <param name="geometry">Whether to query using a geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
#if NATIVE_WPF
    // WPF prunes this extreme geometry query; RPF currently reaches the root filter.
    [Arguments(true)]
#endif
    public async Task FiniteChildAndClipCanProduceUnboundedIntersection(bool geometry)
    {
        const double Multiplier = -3;
        const int Exponent = 970;
        const double QueryY = 0.25;
        const double QueryHeight = 0.5;
        var rectangle = new Rect(Multiplier * Math.ScaleB(1D, Exponent), 0, double.MaxValue, 1);
        var intersection = rectangle;
        intersection.Intersect(rectangle);
        var child = new DrawingVisual();
        using (var context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, rectangle);
        }

        var clip = new RectangleGeometry(rectangle);
        clip.Freeze();
        child.Clip = clip;
        var root = new ContainerVisual();
        _ = root.Children.Add(child);
        var filters = new List<DependencyObject>();
        var hits = new List<HitTestResult>();
        HitTestParameters parameters = geometry
            ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(double.MaxValue, QueryY, 1, QueryHeight)))
            : new PointHitTestParameters(new Point(double.MaxValue, QueryY));
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return HitTestFilterBehavior.Stop;
            },
            hit =>
            {
                hits.Add(hit);
                return HitTestResultBehavior.Continue;
            },
            parameters);

        await Assert.That(double.IsFinite(rectangle.Right)).IsTrue();
        await Assert.That(rectangle.Right < double.MaxValue).IsTrue();
        await Assert.That(double.IsPositiveInfinity(intersection.Width)).IsTrue();
        await Assert.That(filters.Count).IsEqualTo(geometry ? 0 : 1);
        await Assert.That(hits.Count).IsEqualTo(0);
        if (geometry)
        {
            return;
        }

        await Assert.That(filters[0]).IsSameReferenceAs(root);
    }
}
