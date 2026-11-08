// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies live opacity masks on the viewport visual.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Viewport3DVisualOpacityMaskTests
{
    /// <summary>The width and height of the viewport.</summary>
    private const int Extent = 100;

#if NATIVE_WPF
    /// <summary>The pixel inside the left-hand viewport.</summary>
    private const int SiblingSampleX = 32;

#endif

    /// <summary>A point in the projected triangle.</summary>
    private static readonly Point Sample = new(50, 60);

#if NATIVE_WPF
    /// <summary>Verifies the reference assembly loaded by the oracle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(Viewport3DVisual).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Verifies default null, shared visual state, assignment, and clearing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacityMaskRetainsBrushIdentityAndClearsToNull()
    {
        var viewport = new Viewport3DVisual();
        var container = new ContainerVisual();
        var initial = viewport.OpacityMask;
        var brush = new SolidColorBrush(Colors.Red);
        viewport.OpacityMask = brush;
        container.OpacityMask = brush;
        var assigned = viewport.OpacityMask;
        var viewportMask = VisualTreeHelper.GetOpacityMask(viewport);
        var containerMask = VisualTreeHelper.GetOpacityMask(container);
        viewport.OpacityMask = null;
        var cleared = VisualTreeHelper.GetOpacityMask(viewport);
        var retained = VisualTreeHelper.GetOpacityMask(container);

        await Assert.That(initial).IsNull();
        await Assert.That(assigned).IsSameReferenceAs(brush);
        await Assert.That(viewportMask).IsSameReferenceAs(brush);
        await Assert.That(containerMask).IsSameReferenceAs(brush);
        await Assert.That(cleared).IsNull();
        await Assert.That(retained).IsSameReferenceAs(brush);
        await Assert.That(static () => VisualTreeHelper.GetOpacityMask(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that dispatcher checks distinguish owner access and foreign mutable brushes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacityMaskRejectsForeignMutableBrushesAndAcceptsFrozenBrushes()
    {
        var owner = new Viewport3DVisual();
        var completion = new TaskCompletionSource<(SolidColorBrush Mutable, SolidColorBrush Frozen, Exception? Read, Exception? Write)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                var frozen = new SolidColorBrush(Colors.Red);
                frozen.Freeze();
                var read = CaptureAccessFailure(() => _ = owner.OpacityMask);
                var write = CaptureAccessFailure(() => owner.OpacityMask = frozen);
                completion.SetResult((new(Colors.Blue), frozen, read, write));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        var (mutable, frozen, readFailure, writeFailure) = await completion.Task;
        var initial = new SolidColorBrush(Colors.White);
        var viewport = new Viewport3DVisual { OpacityMask = initial };
        var assignmentFailure = CaptureAccessFailure(() => viewport.OpacityMask = mutable);
        var afterRejection = viewport.OpacityMask;
        viewport.OpacityMask = frozen;
        var accepted = viewport.OpacityMask;

        await Assert.That(readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(assignmentFailure).IsTypeOf<ArgumentException>();
        await Assert.That(afterRejection).IsSameReferenceAs(initial);
        await Assert.That(accepted).IsSameReferenceAs(frozen);
    }

    /// <summary>Verifies that a transparent mask preserves geometry bounds and point hits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TransparentOpacityMaskPreservesViewportAndParentBoundsAndHits()
    {
        var (root, viewport) = CreateScene();
        var originalParentBounds = root.DescendantBounds;
        var originalContentBounds = viewport.ContentBounds;
        var originalDescendantBounds = viewport.DescendantBounds;
        var originalHit = VisualTreeHelper.HitTest(root, Sample);
        viewport.OpacityMask = new SolidColorBrush(Colors.Transparent);
        var maskedParentBounds = root.DescendantBounds;
        var maskedContentBounds = viewport.ContentBounds;
        var maskedDescendantBounds = viewport.DescendantBounds;
        var maskedHit = VisualTreeHelper.HitTest(root, Sample);
        var viewportHit = viewport.HitTest(Sample);

        await Assert.That(originalHit).IsNotNull();
        await Assert.That(maskedHit).IsNotNull();
        await Assert.That(viewportHit).IsNotNull();
        await Assert.That(maskedParentBounds).IsEqualTo(originalParentBounds);
        await Assert.That(maskedContentBounds).IsEqualTo(originalContentBounds);
        await Assert.That(maskedDescendantBounds).IsEqualTo(originalDescendantBounds);
    }

#if NATIVE_WPF
    /// <summary>Verifies non-rendering viewports still size an ancestor's relative mask.</summary>
    /// <param name="opacity">The opacity that prevents the second viewport from painting.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.NaN)]
    public async Task AncestorMaskIncludesInvisibleViewportBounds(double opacity)
    {
        var (root, sibling) = CreateMaskedSiblingScene();
        Point sample = new(SiblingSampleX, Sample.Y);
        var bothVisible = RenderAlpha(root, sample);
        sibling.Opacity = opacity;
        var invisible = RenderAlpha(root, sample);
        root.Children.Remove(sibling);
        var removed = RenderAlpha(root, sample);

        await Assert.That(bothVisible).IsGreaterThan((byte)0);
        await Assert.That(invisible).IsEqualTo(bothVisible);
        await Assert.That(removed).IsLessThan(invisible);
    }

    /// <summary>Verifies hidden or transparent element branches still size an ancestor's relative mask.</summary>
    /// <param name="hide">Whether to hide the element instead of setting zero opacity.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AncestorMaskIncludesUnpaintedElementBranchBounds(bool hide)
    {
        var (root, sibling) = CreateMaskedSiblingScene();
        root.Children.Remove(sibling);
        var branch = new ViewportHolder(sibling);
        branch.Measure(new(Extent, Extent));
        branch.Arrange(new(0, 0, Extent, Extent));
        _ = root.Children.Add(branch);
        Point sample = new(SiblingSampleX, Sample.Y);
        var bothVisible = RenderAlpha(root, sample);
        if (hide)
        {
            branch.Visibility = Visibility.Hidden;
        }
        else
        {
            branch.Opacity = 0;
        }

        var invisible = RenderAlpha(root, sample);
        root.Children.Remove(branch);
        var removed = RenderAlpha(root, sample);

        await Assert.That(bothVisible).IsGreaterThan((byte)0);
        await Assert.That(invisible).IsEqualTo(bothVisible);
        await Assert.That(removed).IsLessThan(invisible);
    }

    /// <summary>Verifies deeply nested geometry remains part of an ancestor's relative mask bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorMaskIncludesDeeplyNestedModelBounds()
    {
        const int GroupDepth = 140;
        var (root, sibling) = CreateMaskedSiblingScene();
        var visual = (ModelVisual3D)sibling.Children[0];
        var original = visual.Content;
        Model3D nested = original;
        for (var index = 0; index < GroupDepth; index++)
        {
            var group = new Model3DGroup();
            group.Children.Add(nested);
            nested = group;
        }

        visual.Content = nested;
        sibling.Opacity = 0;
        Point sample = new(SiblingSampleX, Sample.Y);
        var deep = RenderAlpha(root, sample);
        visual.Content = original;
        var shallow = RenderAlpha(root, sample);
        root.Children.Remove(sibling);
        var removed = RenderAlpha(root, sample);

        await Assert.That(deep).IsEqualTo(shallow);
        await Assert.That(removed).IsLessThan(deep);
    }

    /// <summary>Verifies ancestor mask bounds include both nested visual transforms.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorMaskComposesNestedVisualTransforms()
    {
        const double PartialOffset = 0.4;
        var (root, sibling) = CreateMaskedSiblingScene();
        sibling.Opacity = 0;
        Point sample = new(SiblingSampleX, Sample.Y);
        var flat = RenderAlpha(root, sample);
        var child = (ModelVisual3D)sibling.Children[0];
        _ = sibling.Children.Remove(child);
        child.Transform = new TranslateTransform3D(PartialOffset, 0, 0);
        var parent = new ModelVisual3D { Transform = new TranslateTransform3D(PartialOffset, 0, 0) };
        parent.Children.Add(child);
        sibling.Children.Add(parent);
        var nested = RenderAlpha(root, sample);
        parent.Transform = Transform3D.Identity;
        var withoutParentTransform = RenderAlpha(root, sample);

        await Assert.That(nested).IsEqualTo(flat);
        await Assert.That(withoutParentTransform).IsLessThan(nested);
    }

    /// <summary>Verifies brush alpha and live opacity against the Windows composition engine.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacityMaskMultipliesRenderedAlphaAndTracksBrushEdits()
    {
        const byte BrushAlpha = 128;
        const int AlphaRoundingTolerance = 2;
        var (root, viewport) = CreateScene();
        var initial = RenderAlpha(root);
        var brush = new SolidColorBrush(Color.FromArgb(BrushAlpha, 0, 0, 0));
        viewport.OpacityMask = brush;
        var masked = RenderAlpha(root);
        brush.Opacity = 0;
        var edited = RenderAlpha(root);
        viewport.OpacityMask = new SolidColorBrush(Colors.White);
        var replaced = RenderAlpha(root);
        viewport.OpacityMask = null;
        var cleared = RenderAlpha(root);

        await Assert.That(byte.MaxValue - initial).IsLessThanOrEqualTo(AlphaRoundingTolerance);
        await Assert.That(Math.Abs(masked - BrushAlpha)).IsLessThanOrEqualTo(AlphaRoundingTolerance);
        await Assert.That(edited).IsEqualTo((byte)0);
        await Assert.That(Math.Abs(replaced - initial)).IsLessThanOrEqualTo(AlphaRoundingTolerance);
        await Assert.That(Math.Abs(cleared - initial)).IsLessThanOrEqualTo(AlphaRoundingTolerance);
    }

    /// <summary>Verifies the compositor draws no pixels when the masked viewport has no visible opacity.</summary>
    /// <param name="opacity">The non-rendering opacity value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.NaN)]
    public async Task RelativeMaskWithInvisibleViewportPaintsNoPixels(double opacity)
    {
        var (root, viewport) = CreateScene();
        var initial = RenderAlpha(root);
        viewport.Opacity = opacity;
        viewport.OpacityMask = new LinearGradientBrush(Colors.White, Colors.Transparent, 0);
        var masked = RenderAlpha(root);

        await Assert.That(initial).IsGreaterThan((byte)0);
        await Assert.That(masked).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that relative mask coordinates use the inner bounds before the local clip.</summary>
    /// <param name="modelOffset">The horizontal model translation.</param>
    /// <param name="clipWidth">The clip width, or null for the viewport's own clipping.</param>
    /// <param name="leftSample">The sample left of the uncut projected midpoint.</param>
    /// <param name="rightSample">The sample right of the uncut projected midpoint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0.6, 80D, 55D, 74D)]
    [Arguments(1.2, null, 75D, 85D)]
    public async Task RelativeMaskUsesProjectedBoundsBeforeClipping(double modelOffset, double? clipWidth, double leftSample, double rightSample)
    {
        const double Half = 0.5;
        var (root, viewport) = CreateScene();
        ((ModelVisual3D)viewport.Children[0]).Transform = new TranslateTransform3D(modelOffset, 0, 0);
        var left = new Point(leftSample, Sample.Y);
        var right = new Point(rightSample, Sample.Y);
        if (clipWidth is { } width)
        {
            viewport.Clip = new RectangleGeometry(new(0, 0, width, Extent));
        }

        var leftBefore = RenderAlpha(root, left);
        var rightBefore = RenderAlpha(root, right);
        viewport.OpacityMask = new LinearGradientBrush
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, 0),
            GradientStops = new GradientStopCollection
            {
                new(Colors.Red, 0),
                new(Colors.Red, Half),
                new(Colors.Transparent, Half),
                new(Colors.Transparent, 1),
            },
        };
        var maskedLeft = RenderAlpha(root, left);
        var maskedRight = RenderAlpha(root, right);

        await Assert.That(leftBefore).IsGreaterThan((byte)0);
        await Assert.That(rightBefore).IsGreaterThan((byte)0);
        await Assert.That(maskedLeft).IsEqualTo(leftBefore);
        await Assert.That(maskedRight).IsEqualTo((byte)0);
    }

    /// <summary>Verifies opacity masks through normal visual and cache tile playback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisualBrushUsesViewportRootMaskWhileBitmapCacheBrushUsesRootContent()
    {
        var (root, viewport) = CreateScene();
        var visualBrush = new VisualBrush(viewport) { AutoLayoutContent = false };
        var cacheBrush = new BitmapCacheBrush(viewport) { AutoLayoutContent = false, BitmapCache = new() };
        var visualTile = CreateTile(visualBrush);
        var cachedTile = CreateTile(cacheBrush);
        var childCachedTile = CreateTile(new BitmapCacheBrush(root) { AutoLayoutContent = false, BitmapCache = new() });
        var visualBefore = RenderAlpha(visualTile);
        var cachedBefore = RenderAlpha(cachedTile);
        var childCachedBefore = RenderAlpha(childCachedTile);
        viewport.OpacityMask = Brushes.Transparent;
        var visualAfter = RenderAlpha(visualTile);
        var cachedAfter = RenderAlpha(cachedTile);
        var childCachedAfter = RenderAlpha(childCachedTile);
        var originalAfter = RenderAlpha(root);

        await Assert.That(visualBefore).IsGreaterThan((byte)0);
        await Assert.That(cachedBefore).IsGreaterThan((byte)0);
        await Assert.That(childCachedBefore).IsGreaterThan((byte)0);
        await Assert.That(visualAfter).IsEqualTo((byte)0);
        await Assert.That(cachedAfter).IsEqualTo(cachedBefore);
        await Assert.That(childCachedAfter).IsEqualTo((byte)0);
        await Assert.That(originalAfter).IsEqualTo((byte)0);
    }

    /// <summary>Creates two disjoint viewport meshes under a relative ancestor mask.</summary>
    /// <returns>The masked parent and its right-hand viewport.</returns>
    private static (ContainerVisual Root, Viewport3DVisual Sibling) CreateMaskedSiblingScene()
    {
        const double Offset = 0.8;
        const double HalfWidth = 0.6;
        const double HalfHeight = 1.6;
        var (root, left) = CreateScene();
        var (siblingRoot, right) = CreateScene();
        siblingRoot.Children.Remove(right);
        foreach (var (viewport, offset) in new[] { (left, -Offset), (right, Offset) })
        {
            var model = (ModelVisual3D)viewport.Children[0];
            model.Transform = new TranslateTransform3D(offset, 0, 0);
            var mesh = (MeshGeometry3D)((GeometryModel3D)model.Content).Geometry;
            mesh.Positions = new() { new(-HalfWidth, -HalfHeight, 0), new(HalfWidth, -HalfHeight, 0), new(0, HalfHeight, 0) };
        }

        root.OpacityMask = new LinearGradientBrush(Colors.White, Colors.Transparent, 0);
        _ = root.Children.Add(right);
        return (root, right);
    }

    /// <summary>Creates a retained rectangle painted by a tile brush.</summary>
    /// <param name="brush">The fill brush.</param>
    /// <returns>The drawing visual containing the rectangle.</returns>
    private static DrawingVisual CreateTile(Brush brush)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(brush, null, new(0, 0, Extent, Extent));
        return visual;
    }

    /// <summary>Renders a visual and samples a pixel in the projected triangle.</summary>
    /// <param name="visual">The visual to render.</param>
    /// <param name="position">The optional sample point.</param>
    /// <returns>The sampled alpha channel.</returns>
    private static byte RenderAlpha(Visual visual, Point? position = null)
    {
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        var sample = position ?? Sample;
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(Extent, Extent, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixel = new byte[BytesPerPixel];
        bitmap.CopyPixels(new((int)sample.X, (int)sample.Y, 1, 1), pixel, BytesPerPixel, 0);
        return pixel[^1];
    }
#else
    /// <summary>Verifies presentation invalidation without revising or replacing the native scene.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacityMaskObservesTheCurrentBrushWithoutRevisingTheRetainedScene()
    {
        const int AssignmentAndMutationInvalidations = 2;
        var (root, viewport) = CreateScene();
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
        var original = source.Prepare(1, 1);
        var invalidations = 0;
        root.Invalidated += (_, _) => invalidations++;

        var brush = new SolidColorBrush(Colors.White);
        viewport.OpacityMask = brush;
        viewport.OpacityMask = brush;
        brush.Color = Colors.Transparent;
        var edited = invalidations;
        var replacement = new SolidColorBrush(Colors.Red);
        viewport.OpacityMask = replacement;
        brush.Opacity = 0;
        var replaced = invalidations;
        replacement.Opacity = 0;
        var replacementEdited = invalidations;
        viewport.OpacityMask = null;
        replacement.Color = Colors.Blue;
        var cleared = invalidations;
        var current = source.Prepare(1, 1);

        await Assert.That(edited).IsEqualTo(AssignmentAndMutationInvalidations);
        await Assert.That(replaced).IsEqualTo(edited + 1);
        await Assert.That(replacementEdited).IsEqualTo(replaced + 1);
        await Assert.That(cleared).IsEqualTo(replacementEdited + 1);
        await Assert.That(original).IsNotNull();
        await Assert.That(current).IsSameReferenceAs(original);
    }
#endif

    /// <summary>Creates a lit triangle viewed through an orthographic viewport.</summary>
    /// <returns>The scene's parent and viewport visual.</returns>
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
            Viewport = new(0, 0, Extent, Extent),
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
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        return (root, viewport);
    }

    /// <summary>Captures an exception thrown by a dispatcher-affine operation.</summary>
    /// <param name="action">The operation to check.</param>
    /// <returns>The reported exception, or null after successful access.</returns>
    private static Exception? CaptureAccessFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
        catch (ArgumentException exception)
        {
            return exception;
        }
    }
#if NATIVE_WPF
    /// <summary>Hosts a viewport beneath an element with visibility and opacity state.</summary>
    private sealed class ViewportHolder : FrameworkElement
    {
        /// <summary>The hosted viewport visual.</summary>
        private readonly Visual _child;

        /// <summary>Initializes a new instance of the <see cref="ViewportHolder"/> class.</summary>
        /// <param name="child">The hosted visual.</param>
        public ViewportHolder(Visual child)
        {
            _child = child;
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override int VisualChildrenCount => 1;

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _child;
    }

#endif
}
