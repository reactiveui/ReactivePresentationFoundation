// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace ViewportDesktopProbe;

/// <summary>Creates independently authored overlapping indexed quads inside a real desktop control.</summary>
internal sealed class ProbeScene
{
    /// <summary>Gets the native target dimension.</summary>
    internal const int TargetSize = 64;

    /// <summary>Gets the logical desktop client dimension.</summary>
    internal const int ClientSize = 320;

    /// <summary>The checked center pixel.</summary>
    internal const int Center = TargetSize / 2;

    /// <summary>The exposed far-surface sample column.</summary>
    internal const int FarSampleX = 6;

    /// <summary>The shifted near-surface sample column.</summary>
    internal const int MovedSampleX = 8;

    /// <summary>The native BGRA pixel byte count.</summary>
    internal const int PixelBytes = 4;

    /// <summary>The native BGRA red-channel offset.</summary>
    internal const int RedOffset = 2;

    /// <summary>The native BGRA alpha-channel offset.</summary>
    internal const int AlphaOffset = 3;

    /// <summary>The PNG encoder quality parameter.</summary>
    internal const int PngQuality = 100;

    /// <summary>The maximum CLI argument count.</summary>
    internal const int MaximumArguments = 2;

    /// <summary>The independent owner-loop phase deadline.</summary>
    internal const int DeadlineMilliseconds = 15_000;

    /// <summary>The owner-loop polling interval.</summary>
    internal const int PollMilliseconds = 5;

    /// <summary>The native device kind reporting CPU execution.</summary>
    internal const uint CpuDeviceKind = 4;

    /// <summary>The initial camera distance from the near quad.</summary>
    internal const double CameraDistance = 2;

    /// <summary>The orthographic camera world width.</summary>
    internal const double CameraWidth = 2;

    /// <summary>The camera-only horizontal movement.</summary>
    internal const double CameraShift = 1.2;

    /// <summary>The camera near clipping distance.</summary>
    internal const double NearPlane = 0.1;

    /// <summary>The camera far clipping distance.</summary>
    internal const double FarPlane = 10;

    /// <summary>The near quad world half extent.</summary>
    internal const double NearExtent = 0.55;

    /// <summary>The far quad world half extent.</summary>
    internal const double FarExtent = 0.85;

    /// <summary>The floating-point geometry and layout comparison tolerance.</summary>
    internal const double SpatialTolerance = 0.000001;

    /// <summary>The third indexed quad vertex.</summary>
    internal const int ThirdVertex = 2;

    /// <summary>The last indexed quad vertex.</summary>
    internal const int LastVertex = 3;

    /// <summary>The desktop background red channel.</summary>
    internal const byte BackgroundRed = 18;

    /// <summary>The desktop background green channel.</summary>
    internal const byte BackgroundGreen = 24;

    /// <summary>The desktop background blue channel.</summary>
    internal const byte BackgroundBlue = 36;

    /// <summary>Gets the opaque background used to distinguish transparent viewport pixels.</summary>
    internal static readonly Color Background = new(byte.MaxValue, BackgroundRed, BackgroundGreen, BackgroundBlue);

    /// <summary>Initializes a new instance of the <see cref="ProbeScene"/> class.</summary>
    internal ProbeScene()
    {
        Camera = new OrthographicCamera
        {
            Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0),
            Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
        };
        NearModel = Quad(new(byte.MaxValue, byte.MaxValue, 0, 0), NearExtent, 0);
        var models = new Model3DGroup();
        models.Children.Add(NearModel);
        models.Children.Add(Quad(new(byte.MaxValue, 0, byte.MaxValue, 0), FarExtent, -1));
        ModelVisual = new ModelVisual3D { Content = models };
        Control = new Viewport3D
        {
            Width = TargetSize, Height = TargetSize, Camera = Camera,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        Control.Children.Add(ModelVisual);
        Window = new Window
        {
            Title = $"RPF native viewport desktop probe {Environment.ProcessId}", Width = ClientSize, Height = ClientSize,
            Content = new Border { Background = new SolidColorBrush(Background), Child = Control },
        };
    }

    /// <summary>Gets the real desktop window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the displayed viewport control.</summary>
    internal Viewport3D Control { get; }

    /// <summary>Gets the camera mutated in the second phase.</summary>
    internal OrthographicCamera Camera { get; }

    /// <summary>Gets the exact nearest model expected from managed hit testing.</summary>
    internal GeometryModel3D NearModel { get; }

    /// <summary>Gets the real model visual used for the independent world ray.</summary>
    internal ModelVisual3D ModelVisual { get; }

    /// <summary>Finds the source through public visual and drawing APIs after real layout.</summary>
    /// <returns>The source belonging to the displayed control.</returns>
    internal ViewportSceneSource GetSource()
    {
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(Control, 0);
        using var drawing = new DrawingRecorder();
        bridge.RenderDrawing(drawing);
        ViewportSceneSource? source = null;
        foreach (var command in drawing.Commands)
        {
            if (command is not ViewportDrawCommand viewport)
            {
                continue;
            }

            if (source is not null)
            {
                throw new InvalidOperationException("The displayed control produced multiple viewport commands.");
            }

            source = viewport.Source;
        }

        return source ?? throw new InvalidOperationException("The displayed control produced no viewport command.");
    }

    /// <summary>Creates one original counterclockwise indexed quad.</summary>
    /// <param name="color">The emissive surface color.</param>
    /// <param name="extent">The world-space half extent.</param>
    /// <param name="depth">The world-space depth.</param>
    /// <returns>The independently owned model.</returns>
    private static GeometryModel3D Quad(Color color, double extent, double depth) => new()
    {
        Geometry = new MeshGeometry3D
        {
            Positions = [new(-extent, -extent, depth), new(extent, -extent, depth), new(extent, extent, depth), new(-extent, extent, depth)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, LastVertex],
        },
        Material = new EmissiveMaterial { Brush = new SolidColorBrush(color) },
    };
}
