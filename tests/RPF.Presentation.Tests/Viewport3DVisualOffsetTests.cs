// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks how a standalone viewport's offset composes into its two-dimensional parent.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Viewport3DVisualOffsetTests
{
    /// <summary>The viewport rectangle used by the projected scene.</summary>
    private static readonly Rect Viewport = new(0, 0, 100, 100);

    /// <summary>The center point of the viewport in local coordinates.</summary>
    private static readonly Point Center = new(50, 50);

    /// <summary>The position on the scene's triangle that projects to the center.</summary>
    private static readonly Point3D SceneCenter = new(0, 0, -2);

    /// <summary>A translation large enough to separate the old and new scene positions.</summary>
    private static readonly Vector Translation = new(125, -20);

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(Viewport3DVisual).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Checks that the offset starts at zero and that its vector is stored and returned by value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetStartsAtZeroAndStoresAnIndependentVectorValue()
    {
        var viewport = new Viewport3DVisual();
        var initial = viewport.Offset;
        var vector = Translation;
        viewport.Offset = vector;
        var copy = viewport.Offset;
        vector.X = 0;
        copy.Y = 0;
        var assigned = viewport.Offset;
        var separateInstance = new Viewport3DVisual().Offset;
#if NATIVE_WPF
        var visualTreeOffset = VisualTreeHelper.GetOffset(viewport);
#endif
        viewport.Offset = default;
        var reset = viewport.Offset;

        await Assert.That(initial).IsEqualTo(default(Vector));
        await Assert.That(assigned).IsEqualTo(Translation);
        await Assert.That(separateInstance).IsEqualTo(default(Vector));
#if NATIVE_WPF
        await Assert.That(visualTreeOffset).IsEqualTo(Translation);
#endif
        await Assert.That(reset).IsEqualTo(default(Vector));
    }

    /// <summary>Checks that nonfinite coordinates round-trip and can be replaced by finite coordinates.</summary>
    /// <param name="x">The horizontal offset component.</param>
    /// <param name="y">The vertical offset component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity, double.NaN)]
    public async Task OffsetPreservesNonfiniteCoordinates(double x, double y)
    {
        var viewport = new Viewport3DVisual { Offset = new(x, y) };
        var assigned = viewport.Offset;
        viewport.Offset = Translation;
        var recovered = viewport.Offset;

        await Assert.That(assigned.X).IsEqualTo(x);
        await Assert.That(assigned.Y).IsEqualTo(y);
        await Assert.That(recovered).IsEqualTo(Translation);
    }

    /// <summary>Checks that a NaN offset gives the parent unbounded descendants until the offset is replaced.</summary>
    /// <param name="x">The horizontal offset component.</param>
    /// <param name="y">The vertical offset component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, 0D)]
    [Arguments(0D, double.NaN)]
    public async Task NaNOffsetMakesParentBoundsUnboundedUntilReset(double x, double y)
    {
        var (root, viewport, _) = CreateScene();
        var originalRootBounds = root.DescendantBounds;
        var originalLocalBounds = viewport.DescendantBounds;
        viewport.Offset = new(x, y);
        var unbounded = root.DescendantBounds;
        var unchanged = viewport.DescendantBounds;
        viewport.Offset = default;
        var restored = root.DescendantBounds;

        await Assert.That(unbounded.X).IsEqualTo(double.NegativeInfinity);
        await Assert.That(unbounded.Y).IsEqualTo(double.NegativeInfinity);
        await Assert.That(unbounded.Width).IsEqualTo(double.PositiveInfinity);
        await Assert.That(unbounded.Height).IsEqualTo(double.PositiveInfinity);
        await Assert.That(unchanged).IsEqualTo(originalLocalBounds);
        await Assert.That(restored).IsEqualTo(originalRootBounds);
    }

    /// <summary>Checks that the parent normalizes NaN produced by uniting children at the same infinite offset.</summary>
    /// <param name="x">The horizontal offset component shared by both children.</param>
    /// <param name="y">The vertical offset component shared by both children.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.PositiveInfinity, 0D)]
    [Arguments(0D, double.PositiveInfinity)]
    public async Task CoincidentInfiniteOffsetsMakeParentBoundsUnboundedUntilReplaced(double x, double y)
    {
        var (root, first, _) = CreateScene();
        var (second, _) = CreateViewport();
        _ = root.Children.Add(second);
        var expected = root.DescendantBounds;
        first.Offset = new(x, y);
        second.Offset = new(x, y);
        var unbounded = root.DescendantBounds;
        first.Offset = Translation;
        second.Offset = Translation;
        var restored = root.DescendantBounds;
        expected.Offset(Translation);

        await Assert.That(unbounded.X).IsEqualTo(double.NegativeInfinity);
        await Assert.That(unbounded.Y).IsEqualTo(double.NegativeInfinity);
        await Assert.That(unbounded.Width).IsEqualTo(double.PositiveInfinity);
        await Assert.That(unbounded.Height).IsEqualTo(double.PositiveInfinity);
        await Assert.That(restored).IsEqualTo(expected);
    }

    /// <summary>Checks that a foreign thread can read the offset and requires dispatcher access even for an unchanged write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetAllowsForeignThreadReadsAndRejectsForeignThreadWrites()
    {
        var viewport = new Viewport3DVisual { Offset = Translation };
        var completion = new TaskCompletionSource<(Vector Offset, Exception? Failure)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                var offset = viewport.Offset;
                Exception? failure = null;
                try
                {
                    viewport.Offset = Translation;
                }
                catch (InvalidOperationException exception)
                {
                    failure = exception;
                }

                completion.SetResult((offset, failure));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        var result = await completion.Task;

        await Assert.That(result.Offset).IsEqualTo(Translation);
        await Assert.That(result.Failure).IsNotNull();
    }

    /// <summary>Checks that parent projection applies the offset after the local transform and snapshots the result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetComposesAfterTheLocalTransformAndPreservesEarlierSnapshots()
    {
        const double ScaleX = 2;
        const double ScaleY = 3;
        var (root, viewport, model) = CreateScene();
        viewport.Transform = new ScaleTransform(ScaleX, ScaleY);
        viewport.Offset = Translation;
        var local = model.TransformToAncestor(viewport)!.Transform(SceneCenter);
        var snapshot = model.TransformToAncestor(root)!;
        viewport.Offset = default;
        var previous = snapshot.Transform(SceneCenter);
        var current = model.TransformToAncestor(root)!.Transform(SceneCenter);
        var scaledCenter = new Point(Center.X * ScaleX, Center.Y * ScaleY);

        await Assert.That(local).IsEqualTo(Center);
        await Assert.That(previous).IsEqualTo(scaledCenter + Translation);
        await Assert.That(current).IsEqualTo(scaledCenter);
    }

    /// <summary>Checks that moving the viewport translates parent bounds and picking while leaving local coordinates intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetMovesParentBoundsAndPickingWithoutMovingLocalScene()
    {
        var (root, viewport, _) = CreateScene();
        var originalRootBounds = root.DescendantBounds;
        var originalLocalBounds = viewport.ContentBounds;
        var originalDescendantBounds = viewport.DescendantBounds;
        var before = root.HitTest(Center);
        viewport.Offset = Translation;
        var movedRootBounds = root.DescendantBounds;
        var movedLocalBounds = viewport.ContentBounds;
        var movedDescendantBounds = viewport.DescendantBounds;
        var previousLocation = root.HitTest(Center);
        var translatedLocation = root.HitTest(Center + Translation);
        var local = viewport.HitTest(Center);
        originalRootBounds.Offset(Translation);

        await Assert.That(before).IsNotNull();
        await Assert.That(previousLocation).IsNull();
        await Assert.That(translatedLocation).IsNotNull();
        await Assert.That(local).IsNotNull();
        await Assert.That(movedRootBounds).IsEqualTo(originalRootBounds);
        await Assert.That(movedLocalBounds).IsEqualTo(originalLocalBounds);
        await Assert.That(movedDescendantBounds).IsEqualTo(originalDescendantBounds);
    }

#if NATIVE_WPF
    /// <summary>Checks that rendering the parent places the viewport's triangle at its new offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetMovesRenderedViewportWithinParent()
    {
        var (root, viewport, _) = CreateScene();
        var before = RenderAlpha(root, Center);
        viewport.Offset = Translation;
        var previousLocation = RenderAlpha(root, Center);
        var translatedLocation = RenderAlpha(root, Center + Translation);

        await Assert.That(before).IsGreaterThan((byte)0);
        await Assert.That(previousLocation).IsEqualTo((byte)0);
        await Assert.That(translatedLocation).IsEqualTo(before);
    }

    /// <summary>Renders the root offscreen and reads the alpha at a single point.</summary>
    /// <param name="root">The root of the scene to render.</param>
    /// <param name="point">The pixel to read.</param>
    /// <returns>The sampled alpha channel.</returns>
    private static byte RenderAlpha(Visual root, Point point)
    {
        const int PixelWidth = 200;
        const int PixelHeight = 100;
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        var target = new System.Windows.Media.Imaging.RenderTargetBitmap(PixelWidth, PixelHeight, Dpi, Dpi, PixelFormats.Pbgra32);
        target.Render(root);
        var pixel = new byte[BytesPerPixel];
        target.CopyPixels(new((int)point.X, (int)point.Y, 1, 1), pixel, BytesPerPixel, 0);
        return pixel[BytesPerPixel - 1];
    }
#else
    /// <summary>Checks that moving the viewport requests parent presentation and keeps the rendered scene in local coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetInvalidatesParentPresentationAndRetainsLocalScene()
    {
        var (root, viewport, _) = CreateScene();
        using var before = new DrawingRecorder();
        viewport.RenderDrawing(before);
        var initial = (ViewportDrawCommand)before.Commands[0];
        var initialScene = initial.Source.Prepare(1, 1);
        var parentInvalidations = 0;
        root.Invalidated += (_, _) => parentInvalidations++;

        viewport.Offset = Translation;
        viewport.Offset = Translation;
        using var after = new DrawingRecorder();
        viewport.RenderDrawing(after);
        var moved = (ViewportDrawCommand)after.Commands[0];
        var movedScene = moved.Source.Prepare(1, 1);

        await Assert.That(parentInvalidations).IsEqualTo(1);
        await Assert.That(moved.Rect).IsEqualTo(initial.Rect);
        await Assert.That(moved.Source).IsSameReferenceAs(initial.Source);
        await Assert.That(initialScene).IsNotNull();
        await Assert.That(movedScene).IsSameReferenceAs(initialScene);
    }
#endif

    /// <summary>Creates a viewport with a visible, pickable triangle and a two-dimensional parent.</summary>
    /// <returns>The parent, viewport, and triangle visual.</returns>
    private static (ContainerVisual Root, Viewport3DVisual Viewport, ModelVisual3D Model) CreateScene()
    {
        var (viewport, model) = CreateViewport();
        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        return (root, viewport, model);
    }

    /// <summary>Creates a detached viewport with a lit triangle.</summary>
    /// <returns>The viewport and the triangle visual.</returns>
    private static (Viewport3DVisual Viewport, ModelVisual3D Model) CreateViewport()
    {
        const int LastVertexIndex = 2;
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-1, -1, SceneCenter.Z), new(1, -1, SceneCenter.Z), new(0, 1, SceneCenter.Z) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertexIndex },
        };
        var model = new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red)) };
        var viewport = new Viewport3DVisual { Viewport = Viewport };
        viewport.Children.Add(model);
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        return (viewport, model);
    }
}
