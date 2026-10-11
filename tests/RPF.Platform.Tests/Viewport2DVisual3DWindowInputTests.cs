// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.Platform.Tests;

/// <summary>Checks that pointer input of a platform window reaches the elements that a Viewport2DVisual3D hosts.</summary>
[NotInParallel]
public sealed class Viewport2DVisual3DWindowInputTests
{
    /// <summary>The extent of the window root and of the viewport.</summary>
    private const double ViewportExtent = 200;

    /// <summary>The width and height of the hosted panel.</summary>
    private const double PanelExtent = 100;

    /// <summary>The width of one hosted button.</summary>
    private const double HalfPanel = 50;

    /// <summary>The hosted coordinate that a quarter of the viewport extent maps to.</summary>
    private const double HostedQuarter = 25;

    /// <summary>The name that the click of the left button is recorded with.</summary>
    private const string LeftName = "left";

    /// <summary>The name that the click of the right button is recorded with.</summary>
    private const string RightName = "right";

    /// <summary>The camera distance from the surface.</summary>
    private const double CameraDistance = 2;

    /// <summary>The width of the orthographic view that exactly covers the surface.</summary>
    private const double CameraWidth = 2;

    /// <summary>The near plane distance of the camera.</summary>
    private const double NearPlane = 0.1;

    /// <summary>The far plane distance of the camera.</summary>
    private const double FarPlane = 10;

    /// <summary>The index of the third vertex of a quad triangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The index of the fourth vertex of a quad.</summary>
    private const int FourthVertex = 3;

    /// <summary>The supported native wheel packet version.</summary>
    private const uint WheelVersion = 1;

    /// <summary>The vertical wheel detent used for the routing test.</summary>
    private const int WheelDelta = -120;

    /// <summary>A window position over the middle of the left hosted button.</summary>
    private static readonly Point LeftProbe = new(50, 100);

    /// <summary>A window position over the middle of the right hosted button.</summary>
    private static readonly Point RightProbe = new(150, 100);

    /// <summary>A press and release over a hosted button clicks that button and no other.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressAndReleaseOverTheSurfaceClickTheHostedButton()
    {
        var (_, left, right, input) = CreateScene();
        var clicks = new List<string>();
        left.Click += (_, _) => clicks.Add(LeftName);
        right.Click += (_, _) => clicks.Add(RightName);
        try
        {
            input.PointerPressed(RightProbe);
            input.PointerReleased(RightProbe);
            input.PointerPressed(LeftProbe);
            input.PointerReleased(LeftProbe);
        }
        finally
        {
            input.Deactivate();
        }

        await Assert.That(string.Join(",", clicks)).IsEqualTo($"{RightName},{LeftName}");
    }

    /// <summary>Moving the pointer over the surface sets the over state of the hosted button and of the viewport, with a position in the button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MotionOverTheSurfaceHoversTheHostedButton()
    {
        var (viewport, left, right, input) = CreateScene();
        try
        {
            input.PointerMoved(LeftProbe);
            var overLeft = (left.IsMouseOver, right.IsMouseOver, viewport.IsMouseOver);
            var position = Mouse.GetPosition(left);
            input.PointerMoved(RightProbe);
            var overRight = (left.IsMouseOver, right.IsMouseOver);
            input.PointerExited();
            var afterExit = (right.IsMouseOver, viewport.IsMouseOver);

            await Assert.That(overLeft).IsEqualTo((true, false, true));
            await Assert.That(Math.Abs(position.X - HostedQuarter)).IsLessThan(1);
            await Assert.That(Math.Abs(position.Y - HalfPanel)).IsLessThan(1);
            await Assert.That(overRight).IsEqualTo((false, true));
            await Assert.That(afterExit).IsEqualTo((false, false));
        }
        finally
        {
            input.Deactivate();
        }
    }

    /// <summary>A button that is pressed on the surface keeps receiving the motion of the gesture when the pointer leaves the surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GestureOnTheSurfaceFollowsThePointerBeyondIt()
    {
        var (_, left, _, input) = CreateScene();
        var moves = 0;
        left.MouseMove += (_, _) => moves++;
        try
        {
            input.PointerPressed(LeftProbe);
            var before = moves;
            input.PointerMoved(new(ViewportExtent - 1, 1));
            input.PointerReleased(new(ViewportExtent - 1, 1));

            await Assert.That(moves).IsGreaterThan(before);
        }
        finally
        {
            input.Deactivate();
        }
    }

    /// <summary>A wheel turn over the surface is raised on the hosted button under the pointer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WheelOverTheSurfaceReachesTheHostedButton()
    {
        var (_, left, right, input) = CreateScene();
        var wheels = new List<string>();
        left.MouseWheel += (_, _) => wheels.Add(LeftName);
        right.MouseWheel += (_, _) => wheels.Add(RightName);
        input.DispatchWheel(new()
        {
            Version = WheelVersion,
            X = (float)RightProbe.X,
            Y = (float)RightProbe.Y,
            Vertical = WheelDelta,
        });

        await Assert.That(string.Join(",", wheels)).IsEqualTo(RightName);
    }

    /// <summary>A disabled viewport control makes the hosted buttons ignore the pointer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledViewportBlocksTheHostedButtons()
    {
        var (viewport, left, _, input) = CreateScene();
        var clicks = 0;
        left.Click += (_, _) => clicks++;
        viewport.IsEnabled = false;
        try
        {
            input.PointerPressed(LeftProbe);
            input.PointerReleased(LeftProbe);
            var enabled = left.IsEnabled;

            await Assert.That(clicks).IsEqualTo(0);
            await Assert.That(enabled).IsFalse();
        }
        finally
        {
            input.Deactivate();
        }
    }

    /// <summary>Creates a window root with a viewport that shows a surface hosting a panel with two buttons side by side.</summary>
    /// <returns>The viewport, the left and right button, and the input dispatcher of the root.</returns>
    private static (Viewport3D Viewport, Button Left, Button Right, WindowInputDispatcher Input) CreateScene()
    {
        var panel = new Canvas { Width = PanelExtent, Height = PanelExtent };
        var left = new Button { Width = HalfPanel, Height = PanelExtent };
        var right = new Button { Width = HalfPanel, Height = PanelExtent };
        Canvas.SetLeft(right, HalfPanel);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        var viewport = new Viewport3D { Camera = CreateCamera() };
        viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        viewport.Children.Add(CreateSurface(panel));
        var root = new Border { Child = viewport };
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        return (viewport, left, right, new(root));
    }

    /// <summary>Creates a square surface with texture coordinates that start at the top left, hosting a visual.</summary>
    /// <param name="content">The visual to host.</param>
    /// <returns>The surface.</returns>
    private static Viewport2DVisual3D CreateSurface(Visual content)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TextureCoordinates = [new(0, 1), new(1, 1), new(1, 0), new(0, 0)],
            TriangleIndices = [0, 1, ThirdVertex, 0, ThirdVertex, FourthVertex],
        };
        var material = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        return new() { Geometry = mesh, Material = material, Visual = content };
    }

    /// <summary>Creates a camera that looks at the surface along its normal and sees exactly its extent.</summary>
    /// <returns>The camera.</returns>
    private static OrthographicCamera CreateCamera() => new()
    {
        Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0), Width = CameraWidth, NearPlaneDistance = NearPlane, FarPlaneDistance = FarPlane,
    };
}
