// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks how nonfinite geometry query bounds affect the root filter.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperNonfiniteGeometryQueryTests
{
    /// <summary>The size of the root's retained rectangle.</summary>
    private const int RootExtent = 10;

    /// <summary>Root filtering uses the converted path edges, including infinite and unordered edges.</summary>
    /// <param name="x">The query's horizontal position.</param>
    /// <param name="y">The query's vertical position.</param>
    /// <param name="width">The query's width.</param>
    /// <param name="height">The query's height.</param>
    /// <param name="expectedFilters">The number of root filter callbacks.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(double.MaxValue, 0.25, 1.0, 0.5, 0)]
    [Arguments(-double.MaxValue, 0.25, 1.0, 0.5, 0)]
    [Arguments(0.25, double.MaxValue, 0.5, 1.0, 0)]
    [Arguments(double.NaN, 0.25, 1.0, 0.5, 0)]
    [Arguments(0.25, 0.25, double.NaN, 0.5, 0)]
    [Arguments(double.NegativeInfinity, 0.25, 1.0, 0.5, 0)]
    [Arguments(0.25, 0.25, double.PositiveInfinity, 0.5, 1)]
    [Arguments(10.0, 0.25, double.PositiveInfinity, 0.5, 1)]
    [Arguments(11.0, 0.25, double.PositiveInfinity, 0.5, 0)]
    public async Task NonfiniteRectangleQueryFiltersAccordingToPathBounds(double x, double y, double width, double height, int expectedFilters)
    {
        var parameters = new GeometryHitTestParameters(new RectangleGeometry(new Rect(x, y, width, height)));

        await Assert.That(RootFilterCount(parameters)).IsEqualTo(expectedFilters);
    }

    /// <summary>An empty rectangle query cannot reach the root filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyRectangleQuerySkipsRootFilter()
    {
        var parameters = new GeometryHitTestParameters(new RectangleGeometry(Rect.Empty));

        await Assert.That(RootFilterCount(parameters)).IsEqualTo(0);
    }

    /// <summary>An explicit identity transform preserves nonfinite rectangle pruning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityTransformPreservesNonfiniteRectanglePruning()
    {
        var source = new RectangleGeometry(new Rect(RootExtent + 1, 1, double.PositiveInfinity, 1), 0, 0, new MatrixTransform());
        var parameters = new GeometryHitTestParameters(source);

        await Assert.That(RootFilterCount(parameters)).IsEqualTo(0);
    }

    /// <summary>A known rejection uses the saved bounds without reading the other thread's geometry snapshot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisjointRectangleQueryFromAnotherThreadSkipsRootFilter()
    {
        const int TimeoutSeconds = 10;
        GeometryHitTestParameters? parameters = null;
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                parameters = new(new RectangleGeometry(new Rect(RootExtent + 1, 1, double.PositiveInfinity, 1)));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
#if NATIVE_WPF
        owner.SetApartmentState(ApartmentState.STA);
#endif
        owner.Start();
        var completed = owner.Join(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(completed).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(parameters).IsNotNull();
        await Assert.That(RootFilterCount(parameters!)).IsEqualTo(0);
    }

    /// <summary>Other overlapping geometry queries still reach the root filter.</summary>
    /// <param name="variant">The kind of geometry query.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("rounded")]
    [Arguments("translated")]
    [Arguments("path")]
    public async Task OtherOverlappingGeometryQueriesReachRootFilter(string variant)
    {
        const int Extent = 2;
        Rect overlap = new(1, 1, Extent, Extent);
        var source = variant switch
        {
            "rounded" => new RectangleGeometry(overlap, 1, 1),
            "translated" => new RectangleGeometry(new Rect(RootExtent + 1, 1, Extent, Extent), 0, 0, new TranslateTransform(-RootExtent, 0)),
            _ => (Geometry)PathGeometry.CreateFromGeometry(new RectangleGeometry(overlap)),
        };
        var parameters = new GeometryHitTestParameters(source);

        await Assert.That(RootFilterCount(parameters)).IsEqualTo(1);
    }

    /// <summary>Changing the source rectangle before the public snapshot is read preserves the original query.</summary>
    /// <param name="startsInside">Whether the rectangle overlaps the root at construction.</param>
    /// <param name="expectedFilters">The number of root filter callbacks.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 1)]
    public async Task RectangleSourceMutationKeepsOriginalQueryBounds(bool startsInside, int expectedFilters)
    {
        Rect overlapping = new(1, 1, 1, 1);
        Rect unordered = new(double.MaxValue, 1, 1, 1);
        var source = new RectangleGeometry(startsInside ? overlapping : unordered);
        var parameters = new GeometryHitTestParameters(source);

        source.Rect = startsInside ? unordered : overlapping;
        var filters = RootFilterCount(parameters);
        var bounds = parameters.HitGeometry.Bounds;

        await Assert.That(filters).IsEqualTo(expectedFilters);
        await Assert.That(double.IsNaN(bounds.Right)).IsEqualTo(!startsInside);
    }

#if NATIVE_WPF
    /// <summary>A group's shared path figure can change the public snapshot independently of the cached query bounds.</summary>
    /// <param name="startsInside">Whether the group's original geometry overlaps the root.</param>
    /// <param name="expectedFilters">The number of root filter callbacks.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 1)]
    public async Task NativeRootUsesConstructorBoundsAfterGroupFigureMutation(bool startsInside, int expectedFilters)
    {
        var figure = CreateFigure(startsInside ? 1 : double.PositiveInfinity);
        var source = new GeometryGroup();
        source.Children.Add(new PathGeometry([figure]));
        var parameters = new GeometryHitTestParameters(source);

        var replacement = CreateFigure(startsInside ? double.NaN : 1);
        figure.StartPoint = replacement.StartPoint;
        figure.Segments = replacement.Segments;
        var bounds = parameters.HitGeometry.Bounds;
        var filters = RootFilterCount(parameters);

        await Assert.That(bounds.IsEmpty).IsEqualTo(startsInside);
        await Assert.That(filters).IsEqualTo(expectedFilters);
    }

    /// <summary>A NaN arc radius can yield finite native bounds and reach the root filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeBoundsUseLineEndpointsForNaNArcRadius()
    {
        const int End = 2;
        const double VerticalRadius = 0.5;
        var arc = new ArcSegment(new(End, End), new(double.NaN, VerticalRadius), 0, false, SweepDirection.Clockwise, true);
        var figure = new PathFigure(new(1, 1), [arc], false);
        var parameters = new GeometryHitTestParameters(new PathGeometry([figure]));
        var bounds = parameters.HitGeometry.Bounds;
        var filters = RootFilterCount(parameters);

        await Assert.That(bounds).IsEqualTo(new(1, 1, 1, 1));
        await Assert.That(filters).IsEqualTo(1);
    }

    /// <summary>Creates a closed line figure whose horizontal coordinates may be nonfinite.</summary>
    /// <param name="x">The figure's horizontal position.</param>
    /// <returns>The path figure.</returns>
    private static PathFigure CreateFigure(double x)
    {
        const int Top = 1;
        const int Bottom = 2;
        return new(
            new(x, Top),
            [new LineSegment(new(x + 1, Top), true), new LineSegment(new(x + 1, Bottom), true), new LineSegment(new(x, Bottom), true)],
            true);
    }
#endif

    /// <summary>Counts root filter callbacks without traversing the visual or testing its ink.</summary>
    /// <param name="parameters">The geometry query.</param>
    /// <returns>The number of times the filter runs.</returns>
    private static int RootFilterCount(GeometryHitTestParameters parameters)
    {
        var root = new DrawingVisual();
        using (var context = root.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, RootExtent, RootExtent));
        }

        var filters = 0;
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.Stop;
            },
            static _ => HitTestResultBehavior.Stop,
            parameters);
        return filters;
    }
}
