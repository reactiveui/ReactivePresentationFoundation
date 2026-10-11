// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies how two-dimensional geometry queries traverse a viewport visual.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
[TUnit.Core.Executors.Culture("en-US")]
public sealed class Viewport3DVisualGeometryHitTests
{
    /// <summary>The error raised when geometry traversal tests the viewport itself.</summary>
    private const string UnsupportedGeometry = "'GeometryHitTestParameters' HitTestParameters are not supported on 'Viewport3DVisual'.";

    /// <summary>The failure message for an invalid test scene.</summary>
    private const string MissingModel = "Expected a model in the test scene.";

    /// <summary>The query inside the projected triangle.</summary>
    private static readonly Rect CenterQuery = new(50, 60, 1, 1);

    /// <summary>Verifies that testing viewport content throws after filtering and before delivering any result.</summary>
    /// <param name="behavior">The filter decision allowing the viewport itself to be tested.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(HitTestFilterBehavior.Continue)]
    [Arguments(HitTestFilterBehavior.ContinueSkipChildren)]
    public async Task GeometryHitTestThrowsWhenFilterIncludesViewport(HitTestFilterBehavior behavior)
    {
        var viewport = CreateViewport();
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        await Assert.That(() => HitTest(viewport, CenterQuery, behavior, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that excluding the viewport itself never tests its 3D children.</summary>
    /// <param name="behavior">The filter decision preventing the viewport from being tested.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(HitTestFilterBehavior.ContinueSkipSelf)]
    [Arguments(HitTestFilterBehavior.ContinueSkipSelfAndChildren)]
    [Arguments(HitTestFilterBehavior.Stop)]
    public async Task GeometryHitTestReportsNoResultsWhenFilterExcludesViewport(HitTestFilterBehavior behavior)
    {
        var viewport = CreateViewport();
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(viewport, CenterQuery, behavior, filters, results);

        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that bounds alone admit the viewport even when the query misses the projected triangle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestThrowsForProjectionBoundsOutsideTriangle()
    {
        const int BoundsCorner = 12;
        var viewport = CreateViewport();
        var parameters = new GeometryHitTestParameters(new RectangleGeometry(new(BoundsCorner, BoundsCorner, 1, 1)));

        await Assert.That(() => viewport.HitTest(null, static _ => HitTestResultBehavior.Stop, parameters))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
    }

    /// <summary>Verifies that the projected bounds prune queries before the filter is invoked.</summary>
    /// <param name="x">The horizontal coordinate outside the projection.</param>
    /// <param name="y">The vertical coordinate outside the projection.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2, 2)]
    [Arguments(110, 110)]
    public async Task GeometryHitTestSkipsCallbacksOutsideProjectionBounds(int x, int y)
    {
        var viewport = CreateViewport();
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(viewport, new(x, y, 1, 1), HitTestFilterBehavior.Continue, filters, results);

        await Assert.That(filters).IsEmpty();
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that clipping uses the local geometry fill before invoking the filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestSkipsCallbacksOutsideClipFill()
    {
        const int ClipRadius = 15;
        const int QueryCornerX = 64;
        const int QueryCornerY = 74;
        var viewport = CreateViewport();
        viewport.Clip = new EllipseGeometry(CenterQuery.TopLeft, ClipRadius, ClipRadius);
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(viewport, new(QueryCornerX, QueryCornerY, 1, 1), HitTestFilterBehavior.Continue, filters, results);

        await Assert.That(filters).IsEmpty();
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that a viewport without a projected scene is skipped before filtering.</summary>
    /// <param name="removeCamera">Whether the viewport has content but no camera.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeometryHitTestSkipsCallbacksWithoutProjectedScene(bool removeCamera)
    {
        const int OriginQueryExtent = 2;
        var viewport = CreateViewport();
        if (removeCamera)
        {
            viewport.Camera = null;
        }
        else
        {
            viewport.Children.Clear();
        }

        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(viewport, new(-1, -1, OriginQueryExtent, OriginQueryExtent), HitTestFilterBehavior.Continue, filters, results);
        HitTest(viewport, CenterQuery, HitTestFilterBehavior.Continue, filters, results);

        await Assert.That(filters).IsEmpty();
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies invalid viewport dimensions do not admit geometry traversal.</summary>
    /// <param name="width">A zero or infinite viewport width.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.PositiveInfinity)]
    public async Task GeometryHitTestSkipsInvalidViewportDimensions(double width)
    {
        const int ViewportHeight = 100;
        var viewport = CreateViewport();
        viewport.Viewport = new(0, 0, width, ViewportHeight);
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(viewport, CenterQuery, HitTestFilterBehavior.Continue, filters, results);

        await Assert.That(filters).IsEmpty();
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies visual opacity does not prevent geometry traversal.</summary>
    /// <param name="opacity">The opacity applied to the viewport.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(0.5D)]
    public async Task GeometryHitTestIncludesViewportRegardlessOfOpacity(double opacity)
    {
        var viewport = CreateViewport();
        viewport.Opacity = opacity;
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        await Assert.That(() => HitTest(viewport, CenterQuery, HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies transforms on the visual and model contribute to projected bounds.</summary>
    /// <param name="transformModel">Whether to transform the model instead of its visual.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeometryHitTestUsesTransformedProjectedBounds(bool transformModel)
    {
        const int ShiftedQueryX = 90;
        const int UnshiftedQueryX = 12;
        var viewport = CreateViewport();
        var child = (ModelVisual3D)viewport.Children[0];
        var translation = new TranslateTransform3D(1, 0, 0);
        if (transformModel)
        {
            var model = child.Content ?? throw new InvalidOperationException(MissingModel);
            model.Transform = translation;
        }
        else
        {
            child.Transform = translation;
        }

        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();
        HitTest(viewport, new(UnshiftedQueryX, CenterQuery.Y, 1, 1), HitTestFilterBehavior.Continue, filters, results);
        await Assert.That(filters).IsEmpty();

        await Assert.That(() => HitTest(viewport, new(ShiftedQueryX, CenterQuery.Y, 1, 1), HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies a finite non-affine matrix contributes projected bounds.</summary>
    /// <param name="transformModel">Whether to transform the model instead of its visual.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeometryHitTestUsesNonAffineTransform(bool transformModel)
    {
        const double PerspectiveComponent = 0.1;
        var viewport = CreateViewport();
        var child = (ModelVisual3D)viewport.Children[0];
        var matrix = Matrix3D.Identity;
        matrix.M14 = PerspectiveComponent;
        var transform = new MatrixTransform3D(matrix);
        if (transformModel)
        {
            var model = child.Content ?? throw new InvalidOperationException(MissingModel);
            model.Transform = transform;
        }
        else
        {
            child.Transform = transform;
        }

        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();
        await Assert.That(() => HitTest(viewport, CenterQuery, HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Checks projective bounds with a corner on the homogeneous zero plane.</summary>
    /// <param name="width">The width of the source bounds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2D)]
    [Arguments(0D)]
    public async Task ProjectiveTransformBoundsHandlesZeroW(double width)
    {
        var matrix = Matrix3D.Identity;
        matrix.M14 = 1;
        var transform = new MatrixTransform3D(matrix);

        var bounds = transform.TransformBounds(new(-1, 0, 0, width, 1, 1));

        await Assert.That(bounds.X).IsEqualTo(double.NegativeInfinity);
        await Assert.That(double.IsNaN(bounds.Y)).IsTrue();
        await Assert.That(double.IsNaN(bounds.Z)).IsTrue();
        await Assert.That(bounds.SizeX).IsEqualTo(width == 0 ? 0 : double.PositiveInfinity);
        await Assert.That(bounds.SizeY).IsEqualTo(0);
        await Assert.That(bounds.SizeZ).IsEqualTo(0);
    }

    /// <summary>Checks projective bounds whose corners have negative and positive homogeneous coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectiveTransformBoundsHandlesNegativeW()
    {
        const int Extent = 2;
        var matrix = Matrix3D.Identity;
        matrix.M14 = 1;
        var transform = new MatrixTransform3D(matrix);

        var bounds = transform.TransformBounds(new(-Extent, 0, 0, Extent, 1, 1));

        await Assert.That(bounds).IsEqualTo(new(0, -1, -1, Extent, Extent, Extent));
    }

    /// <summary>Checks a zero-size box whose projected point is infinite.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectiveTransformBoundsRetainsZeroSizeForInfinitePoint()
    {
        var matrix = Matrix3D.Identity;
        matrix.M14 = -1;
        var transform = new MatrixTransform3D(matrix);

        var bounds = transform.TransformBounds(new(1, 1, 1, 0, 0, 0));

        await Assert.That(bounds.X).IsEqualTo(double.PositiveInfinity);
        await Assert.That(bounds.Y).IsEqualTo(double.PositiveInfinity);
        await Assert.That(bounds.Z).IsEqualTo(double.PositiveInfinity);
        await Assert.That(bounds.SizeX).IsEqualTo(0);
        await Assert.That(bounds.SizeY).IsEqualTo(0);
        await Assert.That(bounds.SizeZ).IsEqualTo(0);
    }

    /// <summary>Verifies a mesh contributes bounds even without a front or back material.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestIncludesMeshWithoutMaterial()
    {
        var viewport = CreateViewport();
        var child = (ModelVisual3D)viewport.Children[0];
        var model = child.Content as GeometryModel3D ?? throw new InvalidOperationException("Expected a geometry model in the test scene.");
        child.Content = new GeometryModel3D { Geometry = model.Geometry };
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        await Assert.That(() => HitTest(viewport, CenterQuery, HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(1);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies bounds include content at more than one depth and position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestIncludesBoundsOfMultipleDepths()
    {
        const int LeftQueryX = 5;
        const int RightQueryX = 95;
        const int ExpectedFilters = 2;
        const double DepthOffset = 0.5;
        var viewport = CreateViewport();
        var nearChild = (ModelVisual3D)viewport.Children[0];
        nearChild.Transform = new TranslateTransform3D(-1, 0, DepthOffset);
        var farChild = new ModelVisual3D
        {
            Content = (nearChild.Content ?? throw new InvalidOperationException(MissingModel)).Clone(),
            Transform = new TranslateTransform3D(1, 0, -DepthOffset),
        };
        viewport.Children.Add(farChild);
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        await Assert.That(() => HitTest(viewport, new(LeftQueryX, CenterQuery.Y, 1, 1), HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(() => HitTest(viewport, new(RightQueryX, CenterQuery.Y, 1, 1), HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(viewport);
        await Assert.That(filters[1]).IsSameReferenceAs(viewport);
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that a foreground hit can stop traversal before the positioned viewport is visited.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestStopsBeforeViewportWhenForegroundResultStops()
    {
        const int ExpectedFilters = 2;
        var (root, _, foreground, query) = CreateLayeredScene();
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        HitTest(root, query, HitTestFilterBehavior.Continue, filters, results, HitTestResultBehavior.Stop);

        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(results.Count).IsEqualTo(1);
        await Assert.That(results[0].VisualHit).IsSameReferenceAs(foreground);
    }

    /// <summary>Verifies that continuing after a foreground hit reaches the viewport using its local coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeometryHitTestReachesPositionedViewportWhenForegroundResultContinues()
    {
        const int ExpectedFilters = 3;
        const int ViewportFilterIndex = 2;
        var (root, viewport, foreground, query) = CreateLayeredScene();
        var filters = new List<DependencyObject>();
        var results = new List<HitTestResult>();

        await Assert.That(() => HitTest(root, query, HitTestFilterBehavior.Continue, filters, results))
            .Throws<NotSupportedException>().WithMessage(UnsupportedGeometry);
        await Assert.That(filters.Count).IsEqualTo(ExpectedFilters);
        await Assert.That(filters[0]).IsSameReferenceAs(root);
        await Assert.That(filters[1]).IsSameReferenceAs(foreground);
        await Assert.That(filters[ViewportFilterIndex]).IsSameReferenceAs(viewport);
        await Assert.That(results.Count).IsEqualTo(1);
        await Assert.That(results[0].VisualHit).IsSameReferenceAs(foreground);
    }

    /// <summary>Records each filter invocation and result in traversal order.</summary>
    /// <param name="root">The visual where traversal begins.</param>
    /// <param name="query">The geometry bounds in the root's coordinates.</param>
    /// <param name="filterBehavior">The decision returned for each filtered visual.</param>
    /// <param name="filters">The recorded filter invocations.</param>
    /// <param name="results">The recorded hit results.</param>
    /// <param name="resultBehavior">The decision returned for each result.</param>
    private static void HitTest(
        Visual root,
        Rect query,
        HitTestFilterBehavior filterBehavior,
        List<DependencyObject> filters,
        List<HitTestResult> results,
        HitTestResultBehavior resultBehavior = HitTestResultBehavior.Continue) =>
        VisualTreeHelper.HitTest(
            root,
            visual =>
            {
                filters.Add(visual);
                return filterBehavior;
            },
            hit =>
            {
                results.Add(hit);
                return resultBehavior;
            },
            new GeometryHitTestParameters(new RectangleGeometry(query)));

    /// <summary>Creates a centered triangle whose projected bounds are smaller than the viewport.</summary>
    /// <returns>The viewport containing the triangle.</returns>
    private static Viewport3DVisual CreateViewport()
    {
        const int ViewportExtent = 100;
        const double CameraDistance = 2;
        const double CameraWidth = 4;
        const double NearDistance = 0.1;
        const double FarDistance = 10;
        const double HalfExtent = 1.6;
        const int LastVertex = 2;
        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, ViewportExtent, ViewportExtent),
            Camera = new OrthographicCamera
            {
                Position = new(0, 0, CameraDistance),
                LookDirection = new(0, 0, -1),
                UpDirection = new(0, 1, 0),
                Width = CameraWidth,
                NearPlaneDistance = NearDistance,
                FarPlaneDistance = FarDistance,
            },
        };
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-HalfExtent, -HalfExtent, 0), new(HalfExtent, -HalfExtent, 0), new(0, HalfExtent, 0) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertex },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red)) });
        return viewport;
    }

    /// <summary>Places a drawing over the transformed viewport and provides a query in their overlap.</summary>
    /// <returns>The parent, viewport, foreground drawing, and parent-local query.</returns>
    private static (ContainerVisual Root, Viewport3DVisual Viewport, DrawingVisual Foreground, Rect Query) CreateLayeredScene()
    {
        const int Scale = 2;
        const int OffsetX = 10;
        const int OffsetY = 15;
        var viewport = CreateViewport();
        viewport.Offset = new(OffsetX, OffsetY);
        viewport.Transform = new ScaleTransform(Scale, Scale);
        var query = new Rect((CenterQuery.X * Scale) + OffsetX, (CenterQuery.Y * Scale) + OffsetY, Scale, Scale);
        var foreground = new DrawingVisual();
        using (var drawing = foreground.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, null, query);
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        _ = root.Children.Add(foreground);
        return (root, viewport, foreground, query);
    }
}
