// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Viewport.Rust.Tests;

/// <summary>Creates independent public-scene fixtures and bounded owner-thread polling.</summary>
internal static class TestViewport
{
    /// <summary>Defines the small raster fixture dimension.</summary>
    internal const int Dimension = 8;

    /// <summary>Defines one deterministic wait deadline.</summary>
    internal const int TimeoutMilliseconds = 5000;

    /// <summary>Defines the original camera fixture position.</summary>
    internal const double CameraDistance = 2;

    /// <summary>Defines poll milliseconds for the retained viewport.</summary>
    private const int PollMilliseconds = 1;

    /// <summary>Defines half extent for the retained viewport.</summary>
    private const double HalfExtent = 0.7;

    /// <summary>Defines camera width for the retained viewport.</summary>
    private const double CameraWidth = 2;

    /// <summary>Defines near distance for the retained viewport.</summary>
    private const double NearDistance = 0.1;

    /// <summary>Defines far distance for the retained viewport.</summary>
    private const double FarDistance = 10;

    /// <summary>Defines last vertex for the retained viewport.</summary>
    private const int LastVertex = 2;

    /// <summary>Acquires a completed frame using bounded owner-thread polling.</summary>
    /// <param name="provider">The native frame provider.</param>
    /// <param name="source">The source owned by the current dispatcher.</param>
    /// <param name="differentSequence">The previous sequence that must not be returned.</param>
    /// <returns>The independently retained completed frame.</returns>
    internal static IViewportFrameLease Frame(RustViewportProvider provider, ViewportSceneSource source, ulong differentSequence = 0)
    {
        IViewportFrameLease? result = null;
        WaitUntil(() =>
        {
            var candidate = provider.AcquireFrame(source, 1, 1);
            if (candidate is not null && candidate.Sequence != differentSequence)
            {
                result = candidate;
                return true;
            }

            candidate?.Dispose();
            return false;
        });
        return result!;
    }

    /// <summary>Creates an actual public scene with one original emissive indexed triangle.</summary>
    /// <returns>The owned viewport visual.</returns>
    internal static Viewport3DVisual Create()
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-HalfExtent, -HalfExtent, 0), new(HalfExtent, -HalfExtent, 0), new(0, HalfExtent, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TriangleIndices = [0, 1, LastVertex],
        };
        var model = new GeometryModel3D { Geometry = mesh, Material = new EmissiveMaterial { Brush = new SolidColorBrush(Colors.Red) } };
        var viewport = new Viewport3DVisual
        {
            Viewport = new(0, 0, Dimension, Dimension),
            Camera = new OrthographicCamera
            {
                Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
                Width = CameraWidth, NearPlaneDistance = NearDistance, FarPlaneDistance = FarDistance,
            },
        };
        viewport.Children.Add(new ModelVisual3D { Content = model });
        return viewport;
    }

    /// <summary>Gets the neutral source through the real retained drawing contract.</summary>
    /// <param name="viewport">The viewport.</param>
    /// <returns>The actual scene source.</returns>
    internal static ViewportSceneSource Source(Viewport3DVisual viewport)
    {
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        return ((ViewportDrawCommand)drawing.Commands[0]).Source;
    }

    /// <summary>Captures distinct actual thread identities without changing owner dispatchers.</summary>
    /// <param name="threads">The recorded thread identities.</param>
    /// <returns>The distinct thread identities.</returns>
    internal static int[] UniqueThreadIds(IEnumerable<int> threads)
    {
        HashSet<int> identities = [];
        foreach (var thread in threads)
        {
            _ = identities.Add(thread);
        }

        var result = new int[identities.Count];
        identities.CopyTo(result);
        return result;
    }

    /// <summary>Executes a cross-thread fixture action while preserving the calling dispatcher.</summary>
    /// <param name="action">The work that must execute on a different OS thread.</param>
    internal static void RunOnWorker(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = ExceptionDispatchInfo.Capture(error);
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeoutMilliseconds))
        {
            throw new TimeoutException("The bounded viewport worker action did not finish.");
        }

        failure?.Throw();
    }

    /// <summary>Waits for a bounded actor condition while delivering correct UI notifications.</summary>
    /// <param name="condition">The condition.</param>
    internal static void WaitUntil(Func<bool> condition)
    {
        var deadline = Environment.TickCount64 + TimeoutMilliseconds;
        while (!condition())
        {
            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException("The bounded viewport actor fixture did not settle.");
            }

            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(PollMilliseconds);
        }
    }
}
