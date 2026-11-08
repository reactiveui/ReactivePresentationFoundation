// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies clipping of a viewport in its local coordinate space.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Viewport3DVisualClipTests
{
    /// <summary>The width and height of the viewport.</summary>
    private const int ViewportExtent = 100;

    /// <summary>The radius of the local ellipse clip.</summary>
    private const int ClipRadius = 15;

    /// <summary>The divisor used to shrink a mutable clip radius.</summary>
    private const int RadiusReduction = 2;

    /// <summary>The scale applied before the parent-relative translation.</summary>
    private const int Scale = 2;

    /// <summary>A point within both the triangle and the ellipse.</summary>
    private static readonly Point Inside = new(50, 60);

    /// <summary>A point on the triangle and within the ellipse's bounds but outside its fill.</summary>
    private static readonly Point OutsideFill = new(37, 48);

    /// <summary>The translation applied after the local scale.</summary>
    private static readonly Vector Offset = new(16, 10);

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop runtime.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(Viewport3DVisual).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Verifies null defaults, reference identity, and clearing for the CLR property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipRetainsTheAssignedGeometryAndClearsToNull()
    {
        var viewport = new Viewport3DVisual();
        var initial = viewport.Clip;
        var clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        clip.Freeze();
        viewport.Clip = clip;
        var assigned = viewport.Clip;
#if NATIVE_WPF
        var treeClip = VisualTreeHelper.GetClip(viewport);
#endif
        viewport.Clip = null;
        var cleared = viewport.Clip;

        await Assert.That(initial).IsNull();
        await Assert.That(assigned).IsSameReferenceAs(clip);
#if NATIVE_WPF
        await Assert.That(treeClip).IsSameReferenceAs(clip);
#endif
        await Assert.That(cleared).IsNull();
    }

    /// <summary>Verifies dispatcher ownership checks preserve the active clip and allow frozen geometry to cross threads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipRejectsForeignMutableGeometryAndAcceptsForeignFrozenGeometry()
    {
        var completion = new TaskCompletionSource<(Geometry Mutable, Geometry Frozen)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                var frozen = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
                frozen.Freeze();
                completion.SetResult((new EllipseGeometry(Inside, ClipRadius, ClipRadius), frozen));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        var (mutable, frozen) = await completion.Task;
        var initial = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        var viewport = new Viewport3DVisual { Clip = initial };
        ArgumentException? failure = null;
        try
        {
            viewport.Clip = mutable;
        }
        catch (ArgumentException exception)
        {
            failure = exception;
        }

        var afterRejection = viewport.Clip;
        viewport.Clip = frozen;
        var afterFrozen = viewport.Clip;

        await Assert.That(failure).IsNotNull();
        await Assert.That(afterRejection).IsSameReferenceAs(initial);
        await Assert.That(afterFrozen).IsSameReferenceAs(frozen);
    }

    /// <summary>Verifies that a mutable clip updates parent bounds before the viewport's transform and offset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipAffectsOnlyParentFacingBoundsAndTracksGeometryEdits()
    {
        var (root, viewport) = CreateScene();
        var originalParentBounds = root.DescendantBounds;
        var originalContentBounds = viewport.ContentBounds;
        var originalDescendantBounds = viewport.DescendantBounds;
        var clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        viewport.Clip = clip;
        var expectedParentBounds = ToParent(clip.Bounds);
        var clippedParentBounds = root.DescendantBounds;
        var clippedContentBounds = viewport.ContentBounds;
        var clippedDescendantBounds = viewport.DescendantBounds;
        clip.RadiusY /= RadiusReduction;
        var expectedEditedBounds = ToParent(clip.Bounds);
        var editedParentBounds = root.DescendantBounds;
        viewport.Clip = null;
        var restoredParentBounds = root.DescendantBounds;

        await Assert.That(clippedParentBounds).IsEqualTo(expectedParentBounds);
        await Assert.That(editedParentBounds).IsEqualTo(expectedEditedBounds);
        await Assert.That(clippedContentBounds).IsEqualTo(originalContentBounds);
        await Assert.That(clippedDescendantBounds).IsEqualTo(originalDescendantBounds);
        await Assert.That(restoredParentBounds).IsEqualTo(originalParentBounds);
    }

    /// <summary>Verifies that point picking tests the geometry fill in viewport-local coordinates before invoking its filter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipExcludesPointHitsOutsideTheLocalGeometryBeforeFiltering()
    {
        var (root, viewport) = CreateScene();
        var excludedPoint = ToParent(OutsideFill);
        var before = root.HitTest(excludedPoint);
        viewport.Clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        var inside = root.HitTest(ToParent(Inside));
        var outside = root.HitTest(excludedPoint);
        var localOutside = viewport.HitTest(OutsideFill);
        var filterVisited = false;
        viewport.HitTest(
            _ =>
            {
                filterVisited = true;
                return HitTestFilterBehavior.Continue;
            },
            static _ => HitTestResultBehavior.Stop,
            new PointHitTestParameters(OutsideFill));
        viewport.Clip = null;
        var restored = root.HitTest(excludedPoint);

        await Assert.That(before).IsNotNull();
        await Assert.That(inside).IsNotNull();
        await Assert.That(outside).IsNull();
        await Assert.That(localOutside).IsNull();
        await Assert.That(filterVisited).IsFalse();
        await Assert.That(restored).IsNotNull();
    }

    /// <summary>Verifies that a geometry query outside the clip fill is excluded before the viewport filter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipPrunesDisjointGeometryHitsBeforeFiltering()
    {
        var (_, viewport) = CreateScene();
        viewport.Clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        var filterVisited = false;
        var hitReported = false;
        viewport.HitTest(
            _ =>
            {
                filterVisited = true;
                return HitTestFilterBehavior.Continue;
            },
            _ =>
            {
                hitReported = true;
                return HitTestResultBehavior.Stop;
            },
            new GeometryHitTestParameters(new RectangleGeometry(new(OutsideFill.X, OutsideFill.Y, 1, 1))));

        await Assert.That(filterVisited).IsFalse();
        await Assert.That(hitReported).IsFalse();
    }

    /// <summary>Verifies that an empty rectangle clip excludes the scene from parent bounds, picking, and rendering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyRectangleClipExcludesTheViewport()
    {
        var (root, viewport) = CreateScene();
        var point = ToParent(Inside);
        var originalHit = root.HitTest(point);
#if NATIVE_WPF
        var originalAlpha = RenderAlpha(root, point);
#endif
        viewport.Clip = new RectangleGeometry(Rect.Empty);
        var emptyBounds = root.DescendantBounds;
        var emptyHit = root.HitTest(point);
#if NATIVE_WPF
        var emptyAlpha = RenderAlpha(root, point);
#endif

        await Assert.That(originalHit).IsNotNull();
        await Assert.That(emptyBounds).IsEqualTo(Rect.Empty);
        await Assert.That(emptyHit).IsNull();
#if NATIVE_WPF
        await Assert.That(originalAlpha).IsGreaterThan((byte)0);
        await Assert.That(emptyAlpha).IsEqualTo((byte)0);
#endif
    }

#if NATIVE_WPF
    /// <summary>Verifies that the compositor draws only the part of the viewport inside the transformed clip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipMasksTheRenderedViewportInLocalCoordinates()
    {
        var (root, viewport) = CreateScene();
        var point = ToParent(OutsideFill);
        var original = RenderAlpha(root, point);
        viewport.Clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        var inside = RenderAlpha(root, ToParent(Inside));
        var outside = RenderAlpha(root, point);

        await Assert.That(original).IsGreaterThan((byte)0);
        await Assert.That(inside).IsGreaterThan((byte)0);
        await Assert.That(outside).IsEqualTo((byte)0);
    }

    /// <summary>Renders a WPF visual and reads the alpha channel at one pixel.</summary>
    /// <param name="visual">The root of the retained scene.</param>
    /// <param name="point">The pixel position.</param>
    /// <returns>The alpha channel of the requested pixel.</returns>
    private static byte RenderAlpha(Visual visual, Point point)
    {
        const int BitmapExtent = 224;
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(BitmapExtent, BitmapExtent, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixel = new byte[BytesPerPixel];
        bitmap.CopyPixels(new((int)point.X, (int)point.Y, 1, 1), pixel, BytesPerPixel, 0);
        return pixel[^1];
    }
#else
    /// <summary>Verifies that live geometry updates invalidate presentation and that previous clips are detached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipInvalidatesPresentationWithoutRevisingTheRetainedScene()
    {
        const int ExpectedInvalidationsAfterAssignmentAndEdit = 2;
        var (root, viewport) = CreateScene();
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
        var original = source.Prepare(1, 1);
        var invalidations = 0;
        root.Invalidated += (_, _) => invalidations++;

        var clip = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        viewport.Clip = clip;
        viewport.Clip = clip;
        clip.RadiusY /= RadiusReduction;
        var edited = invalidations;
        var replacement = new EllipseGeometry(Inside, ClipRadius, ClipRadius);
        viewport.Clip = replacement;
        clip.RadiusX /= RadiusReduction;
        var replaced = invalidations;
        replacement.RadiusY /= RadiusReduction;
        var replacementEdited = invalidations;
        viewport.Clip = null;
        replacement.RadiusX /= RadiusReduction;
        var cleared = invalidations;
        var current = source.Prepare(1, 1);

        await Assert.That(edited).IsEqualTo(ExpectedInvalidationsAfterAssignmentAndEdit);
        await Assert.That(replaced).IsEqualTo(edited + 1);
        await Assert.That(replacementEdited).IsEqualTo(replaced + 1);
        await Assert.That(cleared).IsEqualTo(replacementEdited + 1);
        await Assert.That(original).IsNotNull();
        await Assert.That(current).IsSameReferenceAs(original);
    }
#endif

    /// <summary>Builds a lit triangle beneath a transformed and translated viewport visual.</summary>
    /// <returns>The two-dimensional parent and its viewport.</returns>
    private static (ContainerVisual Root, Viewport3DVisual Viewport) CreateScene()
    {
        const double HalfExtent = 1.6;
        const double CameraDistance = 2;
        const double CameraWidth = 4;
        const double NearDistance = 0.1;
        const double FarDistance = 10;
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
            Transform = new ScaleTransform(Scale, Scale),
            Offset = Offset,
        };
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-HalfExtent, -HalfExtent, 0), new(HalfExtent, -HalfExtent, 0), new(0, HalfExtent, 0) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertex },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red)) });
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        return (root, viewport);
    }

    /// <summary>Maps a local point to the parent's coordinate system.</summary>
    /// <param name="point">The local point.</param>
    /// <returns>The positioned point.</returns>
    private static Point ToParent(Point point) => new((point.X * Scale) + Offset.X, (point.Y * Scale) + Offset.Y);

    /// <summary>Maps local bounds to the parent's coordinate system.</summary>
    /// <param name="bounds">The local bounds.</param>
    /// <returns>The positioned rectangle.</returns>
    private static Rect ToParent(Rect bounds) => new(ToParent(bounds.TopLeft), ToParent(bounds.BottomRight));
}
