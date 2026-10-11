// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks opacity storage, rendering, and picking for a standalone viewport.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Viewport3DVisualOpacityTests
{
    /// <summary>The extent of the viewport and its offscreen target.</summary>
    private const int Extent = 64;

    /// <summary>The pixel sampled inside the triangle.</summary>
    private const int Sample = Extent / 2;

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(Viewport3DVisual).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Checks that opacity starts at one and preserves the supplied double.</summary>
    /// <param name="opacity">The value to assign.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(-0.25D)]
    [Arguments(0.5D)]
    [Arguments(1.25D)]
    [Arguments(double.NaN)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.PositiveInfinity)]
    public async Task OpacityStartsAtOneAndPreservesAssignedValue(double opacity)
    {
        var viewport = new Viewport3DVisual();
        var initial = viewport.Opacity;
        viewport.Opacity = opacity;
        var stored = BitConverter.DoubleToInt64Bits(viewport.Opacity);

        await Assert.That(initial).IsEqualTo(1D);
        await Assert.That(stored).IsEqualTo(BitConverter.DoubleToInt64Bits(opacity));
    }

    /// <summary>Checks that assigning positive zero preserves the previously stored negative zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpacityPreservesNegativeZeroWhenAssignedPositiveZero()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var viewport = new Viewport3DVisual { Opacity = negativeZero };
        var initial = BitConverter.DoubleToInt64Bits(viewport.Opacity);
        viewport.Opacity = 0D;
        var stored = BitConverter.DoubleToInt64Bits(viewport.Opacity);

        await Assert.That(initial).IsEqualTo(long.MinValue);
        await Assert.That(stored).IsEqualTo(long.MinValue);
    }

    /// <summary>Checks that repeated NaN assignments store the latest NaN payload.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpacityReplacesNaNPayload()
    {
        const long NanPayload = 0x7FF8_0000_0000_0001L;
        var viewport = new Viewport3DVisual { Opacity = double.NaN };
        viewport.Opacity = BitConverter.Int64BitsToDouble(NanPayload);
        var stored = BitConverter.DoubleToInt64Bits(viewport.Opacity);

        await Assert.That(stored).IsEqualTo(NanPayload);
    }

    /// <summary>Checks that both opacity accessors require the owning thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpacityRejectsForeignThreadReadsAndUnchangedWrites()
    {
        var viewport = new Viewport3DVisual();
        var failures = await Task.Factory.StartNew(
            static state =>
            {
                var visual = (Viewport3DVisual)state!;
                return (Read: CaptureInvalidOperation(() => _ = visual.Opacity), Write: CaptureInvalidOperation(() => visual.Opacity = 1D));
            },
            viewport,
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        await Assert.That(failures.Read).IsNotNull();
        await Assert.That(failures.Write).IsNotNull();
    }

    /// <summary>Checks that composition uses effective opacity while hit testing still finds the mesh.</summary>
    /// <param name="opacity">The value to assign.</param>
    /// <param name="effective">The expected opacity applied during composition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D, 0D)]
    [Arguments(-0.25D, 0D)]
    [Arguments(0.5D, 0.5D)]
    [Arguments(1.25D, 1D)]
    [Arguments(double.NaN, 0D)]
    [Arguments(double.NegativeInfinity, 0D)]
    [Arguments(double.PositiveInfinity, 1D)]
    public async Task OpacityBoundsCompositionAndKeepsScenePickable(double opacity, double effective)
    {
        var viewport = CreateViewport();
        viewport.Opacity = opacity;
        var point = new Point(Sample, Sample);
        var hit = viewport.HitTest(point);
        var rayHits = 0;
        viewport.HitTest(
            null,
            _ =>
            {
                rayHits++;
                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(point));

#if NATIVE_WPF
        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        var actual = ReadRenderedRed(root);
        viewport.Opacity = 1;
        var opaque = ReadRenderedRed(root);
        await Assert.That(opaque).IsGreaterThan((byte)0);
        await Assert.That(actual).IsEqualTo((byte)Math.Round(opaque * effective));
#else
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        var actual = drawing.Commands.Count == 0 ? 0 : ((ViewportDrawCommand)drawing.Commands[0]).Opacity;
        await Assert.That(actual).IsEqualTo(effective);
#endif

        await Assert.That(hit).IsNotNull();
        await Assert.That(rayHits).IsEqualTo(1);
    }

#if NATIVE_WPF
    /// <summary>Reads the red channel at the interior pixel of an offscreen rendering.</summary>
    /// <param name="root">The root to render.</param>
    /// <returns>The red channel.</returns>
    private static byte ReadRenderedRed(Visual root)
    {
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        const int RedChannel = 2;
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(Extent, Extent, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var pixel = new byte[BytesPerPixel];
        bitmap.CopyPixels(new(Sample, Sample, 1, 1), pixel, BytesPerPixel, 0);
        return pixel[RedChannel];
    }
#endif

    /// <summary>Creates a viewport with a visible and pickable triangle.</summary>
    /// <returns>The populated viewport.</returns>
    private static Viewport3DVisual CreateViewport()
    {
        const int LastVertex = 2;
        const double CameraDistance = 5;
        const double CameraWidth = 4;
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-1, -1, 0), new(1, -1, 0), new(0, 1, 0) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertex },
        };
        var viewport = new Viewport3DVisual
        {
            Camera = new OrthographicCamera(new(0, 0, CameraDistance), new(0, 0, -1), new(0, 1, 0), CameraWidth),
            Viewport = new(0, 0, Extent, Extent),
        };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new EmissiveMaterial(Brushes.White)) });
        return viewport;
    }

    /// <summary>Captures an exception on the thread where an operation is executed.</summary>
    /// <param name="operation">The operation to run.</param>
    /// <returns>The exception, if one was thrown.</returns>
    private static InvalidOperationException? CaptureInvalidOperation(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }
}
