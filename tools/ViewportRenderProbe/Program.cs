// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using RPF.Presentation;

namespace ViewportRenderProbe;

/// <summary>Executes original known-pixel scene/camera/depth fixtures through the real optional managed/native adapter.</summary>
[SuppressMessage(
    "Style",
    "SST1449",
    Justification = "This standalone verification tool reports checked results and counters to standard output.")]
internal static class Program
{
    /// <summary>Defines dimension for the retained viewport.</summary>
    private const int Dimension = 64;

    /// <summary>Defines center for the retained viewport.</summary>
    private const int Center = Dimension / 2;

    /// <summary>Defines shifted center for the retained viewport.</summary>
    private const int ShiftedCenter = Dimension / 4;

    /// <summary>Defines timeout milliseconds for the retained viewport.</summary>
    private const int TimeoutMilliseconds = 15_000;

    /// <summary>Defines poll milliseconds for the retained viewport.</summary>
    private const int PollMilliseconds = 5;

    /// <summary>Defines half extent for the retained viewport.</summary>
    private const double HalfExtent = 0.7;

    /// <summary>Defines camera position for the retained viewport.</summary>
    private const double CameraPosition = 2;

    /// <summary>Defines camera width for the retained viewport.</summary>
    private const double CameraWidth = 2;

    /// <summary>Defines camera shift for the retained viewport.</summary>
    private const double CameraShift = 0.5;

    /// <summary>Defines near plane for the retained viewport.</summary>
    private const double NearPlane = 0.1;

    /// <summary>Defines far plane for the retained viewport.</summary>
    private const double FarPlane = 10;

    /// <summary>Defines pixel bytes for the retained viewport.</summary>
    private const int PixelBytes = 4;

    /// <summary>Defines red offset for the retained viewport.</summary>
    private const int RedOffset = 2;

    /// <summary>Defines alpha offset for the retained viewport.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Defines last vertex for the retained viewport.</summary>
    private const int LastVertex = 2;

    /// <summary>Runs the real native pixel/depth probe and returns an honest process result.</summary>
    /// <returns>The operation result.</returns>
    private static int Main()
    {
        try
        {
            Run();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Checks known depth pixels, camera-only reuse and independent image lifetime through the real native provider.</summary>
    private static void Run()
    {
        using var provider = new SoftwareViewportProvider();
        var visual = CreateScene();
        using var drawing = new DrawingRecorder();
        visual.RenderDrawing(drawing);
        var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
        using var first = Acquire(provider, source, 0);
        RequirePixel(first, Center, Center, 0, 0, byte.MaxValue, byte.MaxValue);
        RequirePixel(first, 0, 0, 0, 0, 0, 0);
        var uploads = provider.Statistics.MeshUploadBytes;
        ((OrthographicCamera)visual.Camera!).Position = new(CameraShift, 0, CameraPosition);
        using var moved = Acquire(provider, source, first.Sequence);
        RequirePixel(moved, ShiftedCenter, Center, 0, 0, byte.MaxValue, byte.MaxValue);
        RequirePixel(moved, Center, Center, 0, 0, 0, 0);
        if (provider.Statistics.MeshUploadBytes != uploads)
        {
            throw new InvalidOperationException("A camera-only frame uploaded mesh geometry again.");
        }

        provider.Dispose();
        RequirePixel(first, Center, Center, 0, 0, byte.MaxValue, byte.MaxValue);
        Console.WriteLine($"viewport render passed: {provider.Statistics}");
        first.Dispose();
        moved.Dispose();
        WaitUntil(() => provider.ActiveNativeClientThreads == 0);
    }

    /// <summary>Creates original depth-overlapping public viewport geometry.</summary>
    /// <returns>The operation result.</returns>
    private static Viewport3DVisual CreateScene()
    {
        var camera = new OrthographicCamera
        {
            Position = new(0, 0, CameraPosition), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
            Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
        };
        var visual = new Viewport3DVisual { Camera = camera, Viewport = new(0, 0, Dimension, Dimension) };
        visual.Children.Add(new ModelVisual3D { Content = Model(Colors.Red, 0) });
        visual.Children.Add(new ModelVisual3D { Content = Model(Colors.Green, -1) });
        return visual;
    }

    /// <summary>Creates one original emissive triangle at the requested depth.</summary>
    /// <param name="color">The color.</param>
    /// <param name="depth">The depth.</param>
    /// <returns>The operation result.</returns>
    private static GeometryModel3D Model(Color color, double depth) => new()
    {
        Geometry = new MeshGeometry3D
        {
            Positions = [new(-HalfExtent, -HalfExtent, depth), new(HalfExtent, -HalfExtent, depth), new(0, HalfExtent, depth)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)], TriangleIndices = [0, 1, LastVertex],
        },
        Material = new EmissiveMaterial { Brush = new SolidColorBrush(color) },
    };

    /// <summary>Pumps owner notifications until a changed native frame becomes available.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="source">The source.</param>
    /// <param name="previous">The previous.</param>
    /// <returns>The operation result.</returns>
    private static IViewportFrameLease Acquire(SoftwareViewportProvider provider, ViewportSceneSource source, ulong previous)
    {
        IViewportFrameLease? result = null;
        WaitUntil(() =>
        {
            var frame = provider.AcquireFrame(source, 1, 1);
            if (frame is not null && frame.Sequence != previous)
            {
                result = frame;
                return true;
            }

            frame?.Dispose();
            return false;
        });
        return result!;
    }

    /// <summary>Checks known BGRA pixel values from an actual native image lease.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="blue">The blue.</param>
    /// <param name="green">The green.</param>
    /// <param name="red">The red.</param>
    /// <param name="alpha">The alpha.</param>
    private static void RequirePixel(IViewportFrameLease frame, int x, int y, byte blue, byte green, byte red, byte alpha)
    {
        var offset = checked((y * frame.RowBytes) + (x * PixelBytes));
        var address = frame.PixelAddress;
        if (Marshal.ReadByte(address, offset) == blue && Marshal.ReadByte(address, offset + 1) == green
            && Marshal.ReadByte(address, offset + RedOffset) == red && Marshal.ReadByte(address, offset + AlphaOffset) == alpha)
        {
            return;
        }

        throw new InvalidOperationException($"Unexpected original-fixture BGRA viewport pixel at {x},{y}.");
    }

    /// <summary>Waits a bounded interval while pumping the current owner dispatcher.</summary>
    /// <param name="ready">The ready.</param>
    private static void WaitUntil(Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + TimeoutMilliseconds;
        while (!ready())
        {
            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException("The real native viewport adapter did not produce a bounded frame.");
            }

            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(PollMilliseconds);
        }
    }
}
