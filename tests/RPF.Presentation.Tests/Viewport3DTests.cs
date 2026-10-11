// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks viewport ownership, prepared deltas and independent double ray mathematics.</summary>
public sealed class Viewport3DTests
{
    /// <summary>Missing indexed normals average adjacent unit face normals and supplied prefixes override them.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task MissingMeshNormalsAverageAdjacentFacesWithoutMutatingTheCollection()
    {
        const int extent = 100;
        const double longEdge = 3;
        const double wideEdge = 2;
        const int topVertex = 2;
        const int sideVertex = 3;
        const float minimum = 0.706F;
        const float maximum = 0.709F;
        var mesh = new MeshGeometry3D
        {
            Positions = [new(0, 0, 0), new(wideEdge, 0, 0), new(0, 1, 0), new(0, 0, longEdge), new(0, 0, 0)],
            TriangleIndices = [0, 1, topVertex, 0, sideVertex, 1],
        };
        var viewport = new Viewport3DVisual { Camera = Camera(), Viewport = new(0, 0, extent, extent) };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.White)) });
        var source = Source(viewport);
        var first = source.Prepare(1, 1)!.Meshes.Span[0];
        var generated = first.Vertices.ToArray();
        var originalCount = mesh.Normals.Count;
        mesh.Normals.Add(new(1, 0, 0));
        var withPrefix = source.Prepare(1, 1)!.Meshes.Span[0].Vertices.ToArray();

        await Assert.That(first.NormalMode).IsEqualTo(0U);
        await Assert.That(originalCount).IsEqualTo(0);
        await Assert.That(generated[0].NormalY).IsBetween(minimum, maximum);
        await Assert.That(generated[0].NormalZ).IsBetween(minimum, maximum);
        await Assert.That(generated[1].NormalY).IsBetween(minimum, maximum);
        await Assert.That(generated[1].NormalZ).IsBetween(minimum, maximum);
        await Assert.That(generated[2].NormalZ).IsEqualTo(1F);
        await Assert.That(generated[3].NormalY).IsEqualTo(1F);
        await Assert.That(generated[4].NormalX).IsEqualTo(0F);
        await Assert.That(generated[4].NormalY).IsEqualTo(0F);
        await Assert.That(generated[4].NormalZ).IsEqualTo(0F);
        await Assert.That(withPrefix[0].NormalX).IsEqualTo(1F);
        await Assert.That(withPrefix[1].NormalY).IsBetween(minimum, maximum);
        await Assert.That(withPrefix[1].NormalZ).IsBetween(minimum, maximum);
    }

    /// <summary>Checks actual visual-tree ownership and that layout does not treat model bounds as desired size.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ViewportOwnsActual3DTreeAndArrangesWithoutModelDesiredSize()
    {
        const int ViewportWidth = 400;
        const int ViewportHeight = 200;

        var viewport = new Viewport3D { Camera = Camera() };
        var parent = new ModelVisual3D();
        var child = new ModelVisual3D { Content = Model() };
        parent.Children.Add(child);
        viewport.Children.Add(parent);
        viewport.Measure(new(ViewportWidth, ViewportHeight));
        viewport.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        await Assert.That(VisualTreeHelper.GetChildrenCount(viewport)).IsEqualTo(1);
        var visual = (Viewport3DVisual)VisualTreeHelper.GetChild(viewport, 0);
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(parent), visual)).IsTrue();
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(child), parent)).IsTrue();
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetChild(visual, 0), parent)).IsTrue();
        await Assert.That(visual.Viewport).IsEqualTo(new(0, 0, ViewportWidth, ViewportHeight));
        await Assert.That(viewport.DesiredSize).IsEqualTo(new(0, 0));
        await Assert.That(parent.IsAncestorOf(child)).IsTrue();
        await Assert.That(child.IsDescendantOf(visual)).IsTrue();
        await Assert.That(ReferenceEquals(child.FindCommonVisualAncestor(parent), parent)).IsTrue();
    }

    /// <summary>Checks rejection leaves both trees intact and removed children can be reattached.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task SingleParentAndCycleRejectionPreserveOwnership()
    {
        var first = new ModelVisual3D();
        var second = new ModelVisual3D();
        var child = new ModelVisual3D();
        first.Children.Add(child);
        await Assert.That(Throws<InvalidOperationException>(() => second.Children.Add(child))).IsTrue();
        await Assert.That(second.Children.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(child), first)).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => child.Children.Add(first))).IsTrue();
        await Assert.That(Throws<InvalidOperationException>(() => first.Children.Add(first))).IsTrue();
        _ = first.Children.Remove(child);
        second.Children.Add(child);
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(child), second)).IsTrue();
        var model = Model();
        first.Content = model;
        second.Content = model;
        await Assert.That(ReferenceEquals(first.Content, second.Content)).IsTrue();
    }

    /// <summary>Checks nested visual transforms and descendant bounds use row-vector child-to-parent order.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task VisualTransformsAndBoundsIncludeBothModelAndVisualAncestry()
    {
        const int ParentTranslation = 100;
        const int HorizontalScale = 2;
        const int VerticalScale = 3;
        const int ExpectedWidth = 4;
        const int ExpectedHeight = 6;

        var parent = new ModelVisual3D { Transform = new TranslateTransform3D(ParentTranslation, 0, 0) };
        var child = new ModelVisual3D { Content = Model(), Transform = new ScaleTransform3D(HorizontalScale, VerticalScale, 1) };
        parent.Children.Add(child);
        var local = child.TransformToAncestor(parent).Transform(new(1, 1, 0));
        await Assert.That(local).IsEqualTo(new(HorizontalScale, VerticalScale, 0));
        await Assert.That(parent.TransformToDescendant(child)!.Transform(local)).IsEqualTo(new(1, 1, 0));
        await Assert.That(VisualTreeHelper.GetContentBounds(parent).IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.GetDescendantBounds(parent)).IsEqualTo(new(0, 0, 0, ExpectedWidth, ExpectedHeight, 0));
        await Assert.That(Throws<InvalidOperationException>(() => child.TransformToAncestor(new ModelVisual3D()))).IsTrue();
    }

    /// <summary>Checks transformed ray distance, mesh-local points and all three barycentric weights analytically.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task RayResultsPreserveRootDistanceAndMeshLocalBarycentricCoordinates()
    {
        const int HorizontalScale = 2;
        const int VerticalScale = 3;
        const int TranslationX = 10;
        const int TranslationY = 20;
        const int TranslationZ = 5;
        const int RayX = 11;
        const double RayY = 21.5;
        const int RayZ = 15;
        const int DirectionZ = -10;
        const double ExpectedDistance = 10.0;
        const double ExpectedLocalCoordinate = 0.5;
        const double OtherWeight = 0.25;
        const int LastVertexIndex = 2;
        const double PrimaryWeight = 0.5;

        var root = new ModelVisual3D();
        var mesh = Mesh();
        var geometry = new GeometryModel3D { Geometry = mesh, Material = new DiffuseMaterial(), Transform = new ScaleTransform3D(HorizontalScale, VerticalScale, 1) };
        var child = new ModelVisual3D { Content = geometry, Transform = new TranslateTransform3D(TranslationX, TranslationY, TranslationZ) };
        root.Children.Add(child);
        var results = Hits(root, new(new Point3D(RayX, RayY, RayZ), new Vector3D(0, 0, DirectionZ)));
        await Assert.That(results.Count).IsEqualTo(1);
        var hit = results[0];
        await Assert.That(ReferenceEquals(hit.VisualHit, child)).IsTrue();
        await Assert.That(ReferenceEquals(hit.ModelHit, geometry)).IsTrue();
        await Assert.That(ReferenceEquals(hit.MeshHit, mesh)).IsTrue();
        await Assert.That(hit.PointHit).IsEqualTo(new(ExpectedLocalCoordinate, ExpectedLocalCoordinate, 0));
        await Assert.That(hit.DistanceToRayOrigin).IsEqualTo(ExpectedDistance);
        await Assert.That(hit.VertexIndex1).IsEqualTo(0);
        await Assert.That(hit.VertexIndex2).IsEqualTo(1);
        await Assert.That(hit.VertexIndex3).IsEqualTo(LastVertexIndex);
        await Assert.That(hit.VertexWeight1).IsEqualTo(PrimaryWeight);
        await Assert.That(hit.VertexWeight2).IsEqualTo(OtherWeight);
        await Assert.That(hit.VertexWeight3).IsEqualTo(OtherWeight);
    }

    /// <summary>Checks nearest-first delivery, filter choices, callback stopping, backfaces and singular affine transforms.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task RayTraversalHonorsFilterStopBackMaterialAndDegenerateTransformPolicy()
    {
        const int FarOffset = -5;
        const int ExpectedHits = 2;
        const double InteriorCoordinate = 0.5;
        const int RayDepth = 10;
        const int BackDepth = -10;

        var root = new ModelVisual3D();
        var far = new ModelVisual3D { Content = Model(), Transform = new TranslateTransform3D(0, 0, FarOffset) };
        var near = new ModelVisual3D { Content = Model() };
        root.Children.Add(far);
        root.Children.Add(near);
        var ray = new RayHitTestParameters(new Point3D(InteriorCoordinate, InteriorCoordinate, RayDepth), new Vector3D(0, 0, -1));
        var all = Hits(root, ray);
        await Assert.That(all.Count).IsEqualTo(ExpectedHits);
        await Assert.That(ReferenceEquals(all[0].VisualHit, near)).IsTrue();
        var callbacks = 0;
        VisualTreeHelper.HitTest(
            root,
            null,
            _ =>
            {
                callbacks++;
                return HitTestResultBehavior.Stop;
            },
            ray);
        await Assert.That(callbacks).IsEqualTo(1);
        var filtered = Hits(root, ray, node => ReferenceEquals(node, near) ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue);
        await Assert.That(filtered.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(filtered[0].VisualHit, far)).IsTrue();
        var backRay = new RayHitTestParameters(new Point3D(InteriorCoordinate, InteriorCoordinate, BackDepth), new Vector3D(0, 0, 1));
        await Assert.That(Hits(near, backRay).Count).IsEqualTo(0);
        ((GeometryModel3D)near.Content!).BackMaterial = new DiffuseMaterial();
        await Assert.That(Hits(near, backRay).Count).IsEqualTo(1);
        ((GeometryModel3D)near.Content!).Transform = new ScaleTransform3D(1, 1, 0);
        await Assert.That(Hits(near, ray).Count).IsEqualTo(1);
    }

    /// <summary>Checks camera changes retain mesh/instance arrays while geometry and transform edits update only their own revisions.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task CameraOnlySnapshotsReuseGeometryAndTransformEditsOnlyChangeInstances()
    {
        const int ViewportWidth = 200;
        const int ViewportHeight = 100;
        const int MovedCameraDepth = 12;

        var visual = new Viewport3DVisual { Camera = Camera(), Viewport = new(0, 0, ViewportWidth, ViewportHeight) };
        var model = Model();
        var node = new ModelVisual3D { Content = model };
        visual.Children.Add(node);
        var source = Source(visual);
        var first = source.Prepare(1, 1)!;
        await Assert.That(ReferenceEquals(source.Prepare(1, 1), first)).IsTrue();
        ((PerspectiveCamera)visual.Camera!).Position = new(0, 0, MovedCameraDepth);
        var moved = source.Prepare(1, 1)!;
        await Assert.That(moved.CameraRevision > first.CameraRevision).IsTrue();
        await Assert.That(moved.Meshes.Equals(first.Meshes)).IsTrue();
        await Assert.That(moved.Materials.Equals(first.Materials)).IsTrue();
        await Assert.That(moved.Instances.Equals(first.Instances)).IsTrue();
        node.Transform = new TranslateTransform3D(1, 0, 0);
        var transformed = source.Prepare(1, 1)!;
        await Assert.That(transformed.Meshes.Equals(first.Meshes)).IsTrue();
        await Assert.That(transformed.Instances.Span[0].Id).IsEqualTo(first.Instances.Span[0].Id);
        await Assert.That(transformed.Instances.Span[0].Revision > first.Instances.Span[0].Revision).IsTrue();
        var mesh = (MeshGeometry3D)model.Geometry;
        mesh.Positions[0] = new(-1, 0, 0);
        var edited = source.Prepare(1, 1)!;
        await Assert.That(edited.Meshes.Span[0].Id).IsEqualTo(first.Meshes.Span[0].Id);
        await Assert.That(edited.Meshes.Span[0].Revision > first.Meshes.Span[0].Revision).IsTrue();
        await Assert.That(edited.Instances.Equals(transformed.Instances)).IsTrue();
    }

    /// <summary>Checks material edits do not repack vertices and shared geometry is prepared once.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task MaterialChangesAndSharedMeshesKeepIndependentResourceRevisions()
    {
        const int ViewportWidth = 200;
        const int ViewportHeight = 100;
        const int FullChannel = 255;
        const int FilterRedChannel = 128;
        const int InstanceCount = 2;
        const int SharedTranslation = 3;
        const double TransparentOpacity = 0.5;

        var viewport = new Viewport3DVisual { Camera = Camera(), Viewport = new(0, 0, ViewportWidth, ViewportHeight) };
        var mesh = Mesh();
        var brush = new SolidColorBrush(Color.FromRgb(FullChannel, 0, 0));
        var material = new DiffuseMaterial(brush);
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material) });
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material), Transform = new TranslateTransform3D(SharedTranslation, 0, 0) });
        var source = Source(viewport);
        var first = source.Prepare(1, 1)!;
        await Assert.That(first.Meshes.Length).IsEqualTo(1);
        await Assert.That(first.Materials.Length).IsEqualTo(1);
        await Assert.That(first.Instances.Length).IsEqualTo(InstanceCount);
        material.Color = Color.FromRgb(FilterRedChannel, FullChannel, FullChannel);
        var recolored = source.Prepare(1, 1)!;
        await Assert.That(recolored.Meshes.Equals(first.Meshes)).IsTrue();
        await Assert.That(recolored.Instances.Equals(first.Instances)).IsTrue();
        await Assert.That(recolored.Materials.Span[0].Revision > first.Materials.Span[0].Revision).IsTrue();
        material.Brush.Opacity = TransparentOpacity;
        await Assert.That(Throws<NotSupportedException>(() => source.Prepare(1, 1))).IsTrue();
    }

    /// <summary>Checks DPI dimensions, zero-size retirement, and default infinite orthographic camera preparation.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task DpiAndZeroSizeHaveDeterministicTargetsAndOrthographicDefaultRemainsUnchanged()
    {
        const int CameraDistance = 10;
        const int CameraWidth = 4;
        const int ViewportWidth = 200;
        const int ViewportHeight = 100;
        const double HorizontalDeviceScale = 1.5;
        const int DeviceScale = 2;
        const int ExpectedPixelWidth = 300;
        const int ExpectedPixelHeight = 200;

        var camera = new OrthographicCamera(new Point3D(0, 0, CameraDistance), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), CameraWidth);
        var viewport = new Viewport3DVisual { Camera = camera, Viewport = new(0, 0, ViewportWidth, ViewportHeight) };
        viewport.Children.Add(new ModelVisual3D { Content = Model() });
        var source = Source(viewport);
        var first = source.Prepare(HorizontalDeviceScale, DeviceScale)!;
        await Assert.That(first.PixelWidth).IsEqualTo(ExpectedPixelWidth);
        await Assert.That(first.PixelHeight).IsEqualTo(ExpectedPixelHeight);
        await Assert.That(first.Projection.M33 < 0 && double.IsFinite(first.Projection.M33)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(camera.FarPlaneDistance)).IsTrue();
        var resized = source.Prepare(DeviceScale, DeviceScale)!;
        await Assert.That(resized.TargetRevision > first.TargetRevision).IsTrue();
        await Assert.That(resized.Meshes.Equals(first.Meshes)).IsTrue();
        var retired = 0;
        source.TargetRetired += (_, _) => retired++;
        viewport.Viewport = new(0, 0, 0, ViewportHeight);
        await Assert.That(source.Prepare(1, 1) is null).IsTrue();
        await Assert.That(retired).IsEqualTo(1);
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Checks projected point hits respect near/far clipping and cache updates after geometry changes.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ProjectedPointPickingUsesCameraClippingAndUpdatedGeometry()
    {
        const int ClipDistance = 20;
        const int ViewportExtent = 200;
        const int ViewportCenter = 100;
        const int ClippedDepth = -100;
        const int RelocatedMinimum = 10;
        const int RelocatedMaximum = 12;
        const double RayInterior = 0.5;
        const int RayDepth = 10;

        var camera = Camera();
        camera.FarPlaneDistance = ClipDistance;
        var viewport = new Viewport3DVisual { Camera = camera, Viewport = new(0, 0, ViewportExtent, ViewportExtent) };
        var node = new ModelVisual3D { Content = Model() };
        viewport.Children.Add(node);
        var results = new List<RayMeshGeometry3DHitTestResult>();
        VisualTreeHelper.HitTest(
            viewport,
            null,
            hit =>
            {
                if (hit is RayMeshGeometry3DHitTestResult ray)
                {
                    results.Add(ray);
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new Point(ViewportCenter, ViewportCenter)));
        await Assert.That(results.Count > 0).IsTrue();
        node.Transform = new TranslateTransform3D(0, 0, ClippedDepth);
        results.Clear();
        VisualTreeHelper.HitTest(
            viewport,
            null,
            hit =>
            {
                if (hit is RayMeshGeometry3DHitTestResult ray)
                {
                    results.Add(ray);
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new Point(ViewportCenter, ViewportCenter)));
        await Assert.That(results.Count).IsEqualTo(0);
        node.Transform = Transform3D.Identity;
        var mesh = (MeshGeometry3D)((GeometryModel3D)node.Content!).Geometry;
        mesh.Positions[0] = new(RelocatedMinimum, RelocatedMinimum, 0);
        mesh.Positions[1] = new(RelocatedMaximum, RelocatedMinimum, 0);
        mesh.Positions[2] = new(RelocatedMinimum, RelocatedMaximum, 0);
        await Assert.That(Hits(node, new(new Point3D(RayInterior, RayInterior, RayDepth), new Vector3D(0, 0, -1))).Count).IsEqualTo(0);
    }

    /// <summary>Checks shared model subscriptions do not retain discarded visuals.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Deterministic collection is required to verify shared model subscriptions do not retain discarded visuals.")]
    public async Task SharedModelDoesNotKeepDiscardedVisualOwnerAlive()
    {
        var detached = DetachedVisual();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        await Assert.That(detached.Visual.TryGetTarget(out _)).IsFalse();
        ((MeshGeometry3D)detached.Model.Geometry).Positions[0] = new(-1, 0, 0);
        GC.KeepAlive(detached.RetainedVisual);
    }

    /// <summary>Creates the two-unit right triangle used by analytic ray scenarios.</summary>
    /// <returns>The initialized analytic triangle.</returns>
    private static MeshGeometry3D Mesh()
    {
        const int TriangleExtent = 2;
        const int LastVertexIndex = 2;
        return new()
        {
            Positions = new Point3DCollection { new Point3D(0, 0, 0), new Point3D(TriangleExtent, 0, 0), new Point3D(0, TriangleExtent, 0) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertexIndex },
        };
    }

    /// <summary>Creates shared mesh and mutable opaque red diffuse paint.</summary>
    /// <returns>The initialized mesh and diffuse material model.</returns>
    private static GeometryModel3D Model() => new(Mesh(), new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 0, 0))));

    /// <summary>Creates the shared perspective viewing configuration.</summary>
    /// <returns>The configured perspective camera.</returns>
    private static PerspectiveCamera Camera()
    {
        const int CameraDistance = 10;
        const int FieldOfView = 45;
        return new(new Point3D(0, 0, CameraDistance), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), FieldOfView);
    }

    /// <summary>Obtains the actor-owned source through its retained drawing command.</summary>
    /// <param name="viewport">The live owning viewport.</param>
    /// <returns>The actor-owned retained scene source.</returns>
    private static ViewportSceneSource Source(Viewport3DVisual viewport)
    {
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        return ((ViewportDrawCommand)drawing.Commands[0]).Source;
    }

    /// <summary>Collects managed ray results in their synchronous delivery order.</summary>
    /// <param name="root">The subtree root.</param>
    /// <param name="ray">The root-coordinate query ray.</param>
    /// <param name="filter">The optional synchronous traversal filter.</param>
    /// <returns>The managed results in delivery order.</returns>
    private static List<RayMeshGeometry3DHitTestResult> Hits(Visual3D root, RayHitTestParameters ray, HitTestFilterCallback? filter = null)
    {
        var results = new List<RayMeshGeometry3DHitTestResult>();
        VisualTreeHelper.HitTest(
            root,
            filter,
            hit =>
            {
                results.Add((RayMeshGeometry3DHitTestResult)hit);
                return HitTestResultBehavior.Continue;
            },
            ray);
        return results;
    }

    /// <summary>Checks whether an action throws the requested exception type.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The action under test.</param>
    /// <returns>Whether the expected exception was thrown.</returns>
    private static bool Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    /// <summary>Creates a weak visual reference while retaining its shared model.</summary>
    /// <returns>The retained model, a live shared visual, and the discarded visual's weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (GeometryModel3D Model, ModelVisual3D RetainedVisual, WeakReference<ModelVisual3D> Visual) DetachedVisual()
    {
        var model = Model();
        var retainedVisual = new ModelVisual3D { Content = model };
        var discardedVisual = new ModelVisual3D { Content = model };
        return (model, retainedVisual, new WeakReference<ModelVisual3D>(discardedVisual));
    }
}
