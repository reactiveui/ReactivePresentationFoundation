// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the 3D to 2D transform obtained through the visual tree.</summary>
public sealed class GeneralTransform3DTo2DTests
{
    /// <summary>The viewport origin and dimensions used by the projection fixtures.</summary>
    private static readonly Rect Viewport = new(13, 17, 200, 100);

    /// <summary>The matrix applied between the viewport and the target ancestor.</summary>
    private static readonly Matrix ToParent = new(2, 1, -1, 1, 7, 11);

#if GENERAL_TRANSFORM_3D_TO_2D_WPF_ORACLE
    /// <summary>Verifies the oracle uses the pinned native WPF runtime.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopElevenPointZeroPointZero()
    {
        await Assert.That(typeof(GeneralTransform3DTo2D).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\11.0.0\PresentationCore.dll");
    }
#endif

    /// <summary>Checks the transform is a nonsealed Freezable without public constructors.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task TransformTypeIsCreatedByTheVisualFactory()
    {
        var type = typeof(GeneralTransform3DTo2D);
        await Assert.That(type.BaseType).IsEqualTo(typeof(Freezable));
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.GetConstructors()).IsEmpty();
    }

    /// <summary>Checks the viewport shares its optional transform with the visual tree.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ViewportTransformUsesTheVisualTreeProperty()
    {
        var (startsWithoutTransform, sharesAssignedTransform, clearsSharedTransform) = await OnUiThread(static () =>
        {
            var viewport = new Viewport3DVisual();
            var initial = viewport.Transform;
            var transform = new TranslateTransform(1, 1);
            viewport.Transform = transform;
            var assigned = ReferenceEquals(viewport.Transform, transform) &&
                ReferenceEquals(VisualTreeHelper.GetTransform(viewport), transform);
            viewport.Transform = null!;
            return (initial is null, assigned, VisualTreeHelper.GetTransform(viewport) is null);
        });

        await Assert.That(startsWithoutTransform).IsTrue();
        await Assert.That(sharesAssignedTransform).IsTrue();
        await Assert.That(clearsSharedTransform).IsTrue();
    }

    /// <summary>Checks that a viewport transform affects projection into its parent and preserves earlier snapshots.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ViewportTransformComposesAfterProjection()
    {
        const int OffsetX = 7;
        const int OffsetY = 11;
        const int MutatedOffsetX = 19;
        const int Depth = -2;
        const double Half = 0.5;

        var (viewportPoint, snapshotPoint, updatedPoint) = await OnUiThread(static () =>
        {
            var (viewport, visual) = Attach(CreatePerspective());
            var transform = new TranslateTransform(OffsetX, OffsetY);
            viewport.Transform = transform;
            var ancestor = new ContainerVisual();
            _ = ancestor.Children.Add(viewport);
            var center = new Point3D(0, 0, Depth);
            var local = visual.TransformToAncestor(viewport)!.Transform(center);
            var snapshot = visual.TransformToAncestor(ancestor)!;
            transform.X = MutatedOffsetX;
            return (local, snapshot.Transform(center), visual.TransformToAncestor(ancestor)!.Transform(center));
        });

        var viewportCenter = new Point(Viewport.X + (Viewport.Width * Half), Viewport.Y + (Viewport.Height * Half));
        await Assert.That(viewportPoint).IsEqualTo(viewportCenter);
        await Assert.That(snapshotPoint).IsEqualTo(viewportCenter + new Vector(OffsetX, OffsetY));
        await Assert.That(updatedPoint).IsEqualTo(viewportCenter + new Vector(MutatedOffsetX, OffsetY));
    }

    /// <summary>Checks detached trees, invalid ancestors, and the exception for a missing camera.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task TransformToAncestorDistinguishesDetachedUnrelatedAndMissingCamera()
    {
        Func<Task> nullAncestor = static () => OnUiThread(static () => new ModelVisual3D().TransformToAncestor((Visual)null!));
        var exception = await Assert.That(nullAncestor).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("ancestor");
        await Assert.That(await OnUiThread(static () => new ModelVisual3D().TransformToAncestor(new ContainerVisual()))).IsNull();
        Func<Task> unrelatedAncestor = static () => OnUiThread(static () =>
        {
            var (_, visual) = Attach(CreatePerspective());
            return visual.TransformToAncestor(new ContainerVisual());
        });
        await Assert.That(unrelatedAncestor).Throws<InvalidOperationException>();
        Func<Task> missingCamera = static () => OnUiThread(static () =>
        {
            var (viewport, visual) = Attach(null);
            return visual.TransformToAncestor(viewport);
        });
        await Assert.That(missingCamera).Throws<NullReferenceException>();
    }

    /// <summary>Checks that an unset viewport camera supplies the default perspective projection.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task TransformToAncestorProjectsWithTheDefaultViewportCamera()
    {
        const double HorizontalCoordinate = 0.5;
        const int Depth = -2;
        const int DecimalPlaces = 6;
        const double ExpectedX = 173.355339;
        const int ExpectedY = 67;

        var (usesDefaultCamera, projectedPoint) = await OnUiThread(static () =>
        {
            var viewport = new Viewport3DVisual { Viewport = Viewport };
            var visual = new ModelVisual3D();
            viewport.Children.Add(visual);
            var point = visual.TransformToAncestor(viewport)!.Transform(new(HorizontalCoordinate, 0, Depth));
            return (ReferenceEquals(viewport.ReadLocalValue(Viewport3DVisual.CameraProperty), DependencyProperty.UnsetValue), point);
        });

        await Assert.That(usesDefaultCamera).IsTrue();
        await Assert.That(Math.Round(projectedPoint.X, DecimalPlaces)).IsEqualTo(ExpectedX);
        await Assert.That(projectedPoint.Y).IsEqualTo(ExpectedY);
    }

    /// <summary>Checks child-to-parent order for 3D transforms and the final 2D ancestor transform.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task OrthographicProjectionComposesBothVisualTrees()
    {
        var (local, ancestor, bounds) = await OnUiThread(static () =>
        {
            const int CameraWidth = 20;
            const int ParentOffsetX = 3;
            const int ParentOffsetY = -1;
            const int ChildScaleX = 2;
            const int ChildScaleY = 3;
            const int Depth = -2;

            var (viewport, root) = Attach(new OrthographicCamera(new(), new(0, 0, -1), new(0, 1, 0), CameraWidth));
            var ancestor = AttachAncestor(viewport, new MatrixTransform(ToParent));
            root.Transform = new TranslateTransform3D(ParentOffsetX, ParentOffsetY, 0);
            var child = new ModelVisual3D { Transform = new ScaleTransform3D(ChildScaleX, ChildScaleY, 1) };
            root.Children.Add(child);
            var toAncestor = child.TransformToAncestor(ancestor)!;
            return (
                child.TransformToAncestor(viewport)!.Transform(new(1, 1, Depth)),
                toAncestor.Transform(new(1, 1, Depth)),
                toAncestor.TransformBounds(new(1, 1, Depth, 1, 1, 0)));
        });
        const int LocalX = 163;
        const int LocalY = 47;
        const int AncestorX = 286;
        const int AncestorY = 221;
        const int BoundsY = 191;
        const int BoundsWidth = 70;
        const int BoundsHeight = 50;
        await Assert.That(local).IsEqualTo(new(LocalX, LocalY));
        await Assert.That(ancestor).IsEqualTo(new(AncestorX, AncestorY));
        await Assert.That(bounds).IsEqualTo(new(AncestorX, BoundsY, BoundsWidth, BoundsHeight));
    }

    /// <summary>Checks a matrix camera's view, custom projection and inverse camera transform.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task MatrixCameraAppliesViewProjectionAndInverseCameraTransform()
    {
        var (point, bounds) = await OnUiThread(static () =>
        {
            const double ViewOffsetX = 0.25;
            const double ViewOffsetY = -0.5;
            const double CameraOffsetX = 0.5;
            const double CameraOffsetY = 0.25;
            const double ProjectionScaleX = 2;
            const double Depth = 0.5;
            const double BoxMinimum = -0.25;
            const double BoxDepth = 0.25;
            const double BoxSize = 0.5;
            Rect3D sourceBounds = new(BoxMinimum, BoxMinimum, BoxDepth, BoxSize, BoxSize, BoxSize);
            var view = Matrix3D.Identity;
            view.OffsetX = ViewOffsetX;
            view.OffsetY = ViewOffsetY;
            var projection = Matrix3D.Identity;
            projection.M11 = ProjectionScaleX;
            var (viewport, visual) = Attach(new MatrixCamera(view, projection)
            {
                Transform = new TranslateTransform3D(CameraOffsetX, CameraOffsetY, 0),
            });
            var transform = visual.TransformToAncestor(viewport)!;
            return (transform.Transform(new(0, 0, Depth)), transform.TransformBounds(sourceBounds));
        });
        const int PointX = 63;
        const double PointY = 104.5;
        const int BoundsX = 13;
        const int BoundsY = 92;
        const int BoundsWidth = 100;
        const int BoundsHeight = 25;
        await Assert.That(point).IsEqualTo(new(PointX, PointY));
        await Assert.That(bounds).IsEqualTo(new(BoundsX, BoundsY, BoundsWidth, BoundsHeight));
    }

    /// <summary>Checks the perspective divide for points on either side of the camera.</summary>
    /// <param name="depth">The point's depth.</param>
    /// <param name="expectedX">The expected viewport X coordinate.</param>
    /// <param name="expectedY">The expected viewport Y coordinate.</param>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [Arguments(-2.0, 163.0, 17.0)]
    [Arguments(-0.5, 313.0, -133.0)]
    [Arguments(0.0, double.PositiveInfinity, double.NegativeInfinity)]
    [Arguments(2.0, 63.0, 117.0)]
    public async Task PerspectivePointProjectionIgnoresDepthClipping(double depth, double expectedX, double expectedY)
    {
        var (succeeded, result, transformed) = await OnUiThread(() =>
        {
            var (viewport, visual) = Attach(CreatePerspective());
            var transform = visual.TransformToAncestor(viewport)!;
            Point3D input = new(1, 1, depth);
            return (transform.TryTransform(input, out var result), result, transform.Transform(input));
        });
        const int DecimalPlaces = 10;
        await Assert.That(succeeded).IsTrue();
        await Assert.That(Math.Round(result.X, DecimalPlaces)).IsEqualTo(expectedX);
        await Assert.That(Math.Round(result.Y, DecimalPlaces)).IsEqualTo(expectedY);
        await Assert.That(transformed).IsEqualTo(result);
    }

    /// <summary>Checks bounds that lie inside, outside, or across the perspective camera depth planes.</summary>
    /// <param name="depth">The lower depth of the 3D box.</param>
    /// <param name="depthExtent">The extent of the box along Z.</param>
    /// <param name="x">The expected projected left coordinate, or zero for empty bounds.</param>
    /// <param name="y">The expected projected top coordinate, or zero for empty bounds.</param>
    /// <param name="width">The expected projected width, or zero for empty bounds.</param>
    /// <param name="height">The expected projected height, or zero for empty bounds.</param>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [Arguments(-11.0, 0.0, 0.0, 0.0, 0.0, 0.0)]
    [Arguments(-11.0, 2.0, 122.99100494384766, 44.77777862548828, 12.231224060058594, 12.231212615966797)]
    [Arguments(-10.0, 0.0, 123.0, 47.0, 10.0, 10.0)]
    [Arguments(-2.0, 0.0, 163.0, -33.0, 50.0, 50.0)]
    [Arguments(-2.0, 2.0, 163.0, -133.01800537109375, 150.01800537109375, 150.01800537109375)]
    [Arguments(-0.5, 0.0, 0.0, 0.0, 0.0, 0.0)]
    public async Task PerspectiveBoundsClipAgainstNearAndFarPlanes(double depth, double depthExtent, double x, double y, double width, double height)
    {
        var bounds = await OnUiThread(() =>
        {
            var (viewport, visual) = Attach(CreatePerspective());
            return visual.TransformToAncestor(viewport)!.TransformBounds(new(1, 1, depth, 1, 1, depthExtent));
        });
        if (width == 0)
        {
            await Assert.That(bounds.IsEmpty).IsTrue();
            return;
        }

        const int DecimalPlaces = 4;
        await Assert.That(Math.Round(bounds.X, DecimalPlaces)).IsEqualTo(Math.Round(x, DecimalPlaces));
        await Assert.That(Math.Round(bounds.Y, DecimalPlaces)).IsEqualTo(Math.Round(y, DecimalPlaces));
        await Assert.That(Math.Round(bounds.Width, DecimalPlaces)).IsEqualTo(Math.Round(width, DecimalPlaces));
        await Assert.That(Math.Round(bounds.Height, DecimalPlaces)).IsEqualTo(Math.Round(height, DecimalPlaces));
    }

    /// <summary>Checks zero-area, empty, and off-viewport projected bounds.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task TransformBoundsPreservesNativeEmptyAndDegenerateResults()
    {
        var (empty, point, line, offViewport) = await OnUiThread(static () =>
        {
            const int Depth = -2;
            const int OffViewportCoordinate = 10;
            const int BoxSide = 2;
            Rect3D offViewportBox = new(OffViewportCoordinate, OffViewportCoordinate, Depth, BoxSide, BoxSide, 0);
            var (viewport, visual) = Attach(CreatePerspective());
            var transform = visual.TransformToAncestor(viewport)!;
            return (
                transform.TransformBounds(Rect3D.Empty),
                transform.TransformBounds(new(1, 1, Depth, 0, 0, 0)),
                transform.TransformBounds(new(1, 1, Depth, 1, 0, 0)),
                transform.TransformBounds(offViewportBox));
        });
        Rect expectedEmptyInput = new(-float.MaxValue, -float.MaxValue, double.PositiveInfinity, double.PositiveInfinity);
        await Assert.That(empty).IsEqualTo(expectedEmptyInput);
        await Assert.That(point.IsEmpty).IsTrue();
        await Assert.That(line.IsEmpty).IsTrue();
        const int BoundsX = 613;
        const int BoundsY = -533;
        const int BoundsSize = 100;
        await Assert.That(offViewport).IsEqualTo(new(BoundsX, BoundsY, BoundsSize, BoundsSize));
    }

    /// <summary>Checks that large 2D translations preserve projected bounds dimensions.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task AncestorTranslationPreservesProjectedBoundsDimensions()
    {
        const double Offset = 1e20;
        var bounds = await OnUiThread(static () =>
        {
            const double Depth = 0.5;
            var (viewport, visual) = Attach(new MatrixCamera());
            var ancestor = AttachAncestor(viewport, new TranslateTransform(Offset, Offset));
            return visual.TransformToAncestor(ancestor)!.TransformBounds(new(0, 0, Depth, 1, 1, 0));
        });
        const int Width = 100;
        const int Height = 50;
        await Assert.That(bounds).IsEqualTo(new(Offset, Offset, Width, Height));
    }

    /// <summary>Checks that an off-diagonal ancestor matrix retains indeterminate projected bounds.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task AncestorMatrixPreservesNaNFromInfiniteBoundsCorners()
    {
        var bounds = await OnUiThread(static () =>
        {
            var (viewport, visual) = Attach(new MatrixCamera());
            var ancestor = AttachAncestor(viewport, new MatrixTransform(new Matrix(1, 1, -1, 1, 0, 0)));
            return visual.TransformToAncestor(ancestor)!.TransformBounds(Rect3D.Empty);
        });
        const double ExpectedTop = -(double)float.MaxValue - float.MaxValue;
        await Assert.That(double.IsNaN(bounds.X)).IsTrue();
        await Assert.That(double.IsNaN(bounds.Width)).IsTrue();
        await Assert.That(bounds.Y).IsEqualTo(ExpectedTop);
        await Assert.That(bounds.Height).IsEqualTo(double.PositiveInfinity);
    }

    /// <summary>Checks the native saturated bounds from edges that cross zero homogeneous W.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task BoundsCrossingZeroHomogeneousWRetainNativeSaturation()
    {
        var bounds = await OnUiThread(static () =>
        {
            const double ProjectionOffset = 0.04;
            const double SourceHeight = 2e-38;
            var projection = Matrix3D.Identity;
            projection.M11 = 0;
            projection.M22 = 0;
            projection.M24 = 1;
            projection.M44 = 0;
            projection.OffsetX = ProjectionOffset;
            var (viewport, visual) = Attach(new MatrixCamera(Matrix3D.Identity, projection));
            return visual.TransformToAncestor(viewport)!.TransformBounds(new(0, 0, 0, 1, SourceHeight, 0));
        });
        const double Origin = -float.MaxValue / 2;
        await Assert.That(bounds).IsEqualTo(new(Origin, Origin, float.MaxValue, float.MaxValue));
    }

    /// <summary>Checks that the orthographic camera divides its width by the aspect ratio before computing Y scale.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task OrthographicProjectionRetainsFiniteScaleAtWideAspectRatio()
    {
        const double ViewWidth = 1e308;
        const double PointY = 0.25;
        const double ViewCenter = ViewWidth * 0.5;
        var point = await OnUiThread(static () =>
        {
            const int Depth = -2;
            var (viewport, visual) = Attach(new OrthographicCamera(new(), new(0, 0, -1), new(0, 1, 0), ViewWidth));
            viewport.Viewport = new(0, 0, ViewWidth, 1);
            return visual.TransformToAncestor(viewport)!.Transform(new(0, PointY, Depth));
        });
        await Assert.That(point).IsEqualTo(new(ViewCenter, PointY));
    }

    /// <summary>Checks that a singular camera transform produces a successful NaN projection.</summary>
    /// <param name="horizontalScale">The camera's exact or near-zero horizontal scale.</param>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(1e-16)]
    public async Task SingularCameraTransformProjectsNaN(double horizontalScale)
    {
        var (succeeded, point) = await OnUiThread(() =>
        {
            const double Depth = 0.5;
            var (viewport, visual) = Attach(new MatrixCamera { Transform = new ScaleTransform3D(horizontalScale, 1, 1) });
            var transform = visual.TransformToAncestor(viewport)!;
            return (transform.TryTransform(new(1, 1, Depth), out var point), point);
        });
        await Assert.That(succeeded).IsTrue();
        await Assert.That(double.IsNaN(point.X)).IsTrue();
        await Assert.That(double.IsNaN(point.Y)).IsTrue();
    }

    /// <summary>Checks that nested transform groups append each operation to the existing 3D transform.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task NestedTransformGroupAppendsToTheLeafTransform()
    {
        var point = await OnUiThread(static () =>
        {
            const double LargeOffset = 1e20;
            const double Depth = 0.5;
            var (viewport, parent) = Attach(new MatrixCamera());
            var inner = new Transform3DGroup
            {
                Children =
                {
                    new TranslateTransform3D(LargeOffset, 0, 0),
                    new TranslateTransform3D(-LargeOffset, 0, 0),
                },
            };
            parent.Transform = new Transform3DGroup { Children = { inner } };
            var leaf = new ModelVisual3D { Transform = new TranslateTransform3D(1, 0, 0) };
            parent.Children.Add(leaf);
            return leaf.TransformToAncestor(viewport)!.Transform(new(0, 0, Depth));
        });
        const int CenterX = 113;
        const int CenterY = 67;
        await Assert.That(point).IsEqualTo(new(CenterX, CenterY));
    }

    /// <summary>Checks mutable and frozen copies retain the original projection after the visual tree changes.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ClonePathsPreserveTheFrozenProjectionSnapshot()
    {
        var (originalFrozen, clonesMutable, frozenCopies, reusesFrozen, distinctCopies, points, current) = await OnUiThread(static () =>
        {
            const int Depth = -2;
            const int NewOffset = 2;
            var camera = CreatePerspective();
            var (viewport, visual) = Attach(camera);
            var offset = new TranslateTransform();
            var ancestor = AttachAncestor(viewport, offset);
            var original = visual.TransformToAncestor(ancestor)!;
            var clone = (GeneralTransform3DTo2D)original.Clone();
            var currentClone = (GeneralTransform3DTo2D)original.CloneCurrentValue();
            var frozen = (GeneralTransform3DTo2D)clone.GetAsFrozen();
            var currentFrozen = (GeneralTransform3DTo2D)currentClone.GetCurrentValueAsFrozen();
            camera.Position = new(NewOffset, 0, 0);
            visual.Transform = new TranslateTransform3D(0, NewOffset, 0);
            offset.X = NewOffset;
            Point3D point = new(0, 0, Depth);
            Point[] points = [original.Transform(point), clone.Transform(point), currentClone.Transform(point), frozen.Transform(point), currentFrozen.Transform(point)];
            return (
                original.IsFrozen,
                !clone.IsFrozen && !currentClone.IsFrozen,
                frozen.IsFrozen && currentFrozen.IsFrozen,
                ReferenceEquals(original, original.GetAsFrozen()) && ReferenceEquals(original, original.GetCurrentValueAsFrozen()),
                !ReferenceEquals(original, clone) && !ReferenceEquals(original, currentClone)
                    && !ReferenceEquals(clone, frozen) && !ReferenceEquals(currentClone, currentFrozen),
                points,
                visual.TransformToAncestor(ancestor)!.Transform(point));
        });
        const int DecimalPlaces = 10;
        const int OriginalX = 113;
        const int OriginalY = 67;
        const int CurrentX = 15;
        const int CurrentY = -33;
        await Assert.That(originalFrozen).IsTrue();
        await Assert.That(clonesMutable).IsTrue();
        await Assert.That(frozenCopies).IsTrue();
        await Assert.That(reusesFrozen).IsTrue();
        await Assert.That(distinctCopies).IsTrue();
        foreach (var point in points)
        {
            await Assert.That(point).IsEqualTo(new(OriginalX, OriginalY));
        }

        await Assert.That(Math.Round(current.X, DecimalPlaces)).IsEqualTo(CurrentX);
        await Assert.That(Math.Round(current.Y, DecimalPlaces)).IsEqualTo(CurrentY);
    }

    /// <summary>Checks a hosted visual across a translated surface and the containing viewport.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task HostedPointsMapToSurfaceAndBackThroughViewport()
    {
        const double Scale = 2;
        const double SurfaceX = -0.5;
        const double Tolerance = 1e-8;
        var result = await OnUiThread(static () =>
        {
            const double Extent = 100;
            const double Quarter = 0.25;
            const double CameraDistance = 2;
            const int Third = 2;
            const int Fourth = 3;
            var panel = new Border { Width = Extent, Height = Extent, Background = Brushes.Red };
            var material = new DiffuseMaterial(Brushes.White);
            Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
            var surface = new Viewport2DVisual3D
            {
                Visual = panel,
                Material = material,
                Geometry = new MeshGeometry3D
                {
                    Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
                    TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
                    TriangleIndices = [0, 1, Third, 0, Third, Fourth],
                },
                Transform = new TranslateTransform3D(0, 0, 1),
            };
            var container = new ModelVisual3D();
            container.Children.Add(surface);
            var viewport = new Viewport3D
            {
                Camera = new OrthographicCamera(new(0, 0, CameraDistance), new(0, 0, -1), new(0, 1, 0), CameraDistance),
            };
            viewport.Children.Add(container);
            var root = new Border { Child = viewport };
            var size = new Size(Extent * Scale, Extent * Scale);
            root.Measure(size);
            root.Arrange(new(size));
            var panelSize = new Size(Extent, Extent);
            panel.Measure(panelSize);
            panel.Arrange(new(panelSize));
            var source = new Point(Extent * Quarter, Extent / Scale);
            var onSurface = panel.TransformToAncestor(container)!.Transform(source);
            var projected = panel.TransformToAncestor(root)!.Transform(source);
            var reverse = root.TransformToDescendant(panel)!.Transform(projected);
            return (source, onSurface, projected, reverse);
        });

        await Assert.That(result.onSurface).IsEqualTo(new(SurfaceX, 0, 1));
        await Assert.That(result.projected).IsEqualTo(new(result.source.X * Scale, result.source.Y * Scale));
        await Assert.That((result.reverse - result.source).Length).IsLessThan(Tolerance);
    }

    /// <summary>Creates a viewport with an attached 3D visual.</summary>
    /// <param name="camera">The viewport camera.</param>
    /// <returns>The viewport and its visual child.</returns>
    private static (Viewport3DVisual Viewport, ModelVisual3D Visual) Attach(Camera? camera)
    {
        var viewport = new Viewport3DVisual { Camera = camera, Viewport = Viewport };
        var visual = new ModelVisual3D();
        viewport.Children.Add(visual);
        return (viewport, visual);
    }

    /// <summary>Attaches a viewport to an ancestor through a transformed visual.</summary>
    /// <param name="viewport">The viewport to attach.</param>
    /// <param name="transform">The transform of the intermediate visual.</param>
    /// <returns>The ancestor above the transformed visual.</returns>
    private static ContainerVisual AttachAncestor(Viewport3DVisual viewport, Transform transform)
    {
        var intermediate = new ContainerVisual { Transform = transform };
        _ = intermediate.Children.Add(viewport);
        var ancestor = new ContainerVisual();
        _ = ancestor.Children.Add(intermediate);
        return ancestor;
    }

    /// <summary>Creates a perspective camera with a finite depth range.</summary>
    /// <returns>The perspective camera.</returns>
    private static PerspectiveCamera CreatePerspective()
    {
        const int FieldOfView = 90;
        const int FarDepth = 10;
        return new(new(), new(0, 0, -1), new(0, 1, 0), FieldOfView) { NearPlaneDistance = 1, FarPlaneDistance = FarDepth };
    }

    /// <summary>Observes thread-affine WPF objects on an STA thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The operation that produces the observation.</param>
    /// <returns>The observation task.</returns>
    private static Task<T> OnUiThread<T>(Func<T> action)
    {
#if GENERAL_TRANSFORM_3D_TO_2D_WPF_ORACLE
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }
}
