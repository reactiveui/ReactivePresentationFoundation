// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using DesktopControlLab;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace SdkNativeDesktopFixture;

/// <summary>Reuses the guarded shared real controls/lifetime while arranging a small real animated quad beside media.</summary>
internal sealed class NativeScene
{
    /// <summary>The shared production sample's actual media/scene window.</summary>
    internal MediaViewportLabWindow Window { get; } = new();

    /// <summary>The real animated dependency property retained by the quad.</summary>
    internal AxisAngleRotation3D Rotation { get; } = new(new Vector3D(0, 1, 0), -25);

    /// <summary>The readable actual readiness/counter row.</summary>
    internal TextBlock Status { get; } = new() { FontSize = 16, Foreground = Brushes.Black };

    /// <summary>Initializes a new instance of the <see cref="NativeScene"/> class.</summary>
    internal NativeScene()
    {
        Window.DetachMedia(true);
        ((Border)Window.SceneViewport.VisualParent!).Child = null;
        Window.Content = null;
        var material = Window.SharedSceneMaterial ?? throw new InvalidOperationException("Shared real scene has no frozen material.");
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-1.5, -1, 0), new(1.5, -1, 0), new(1.5, 1, 0), new(-1.5, 1, 0) },
            Normals = new Vector3DCollection { new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1) },
            TextureCoordinates = new PointCollection { new(0, 1), new(1, 1), new(1, 0), new(0, 0) },
            TriangleIndices = new Int32Collection { 0, 1, 2, 0, 2, 3 },
        };
        mesh.Freeze();
        Window.SceneViewport.Children.Clear();
        var lights = new Model3DGroup();
        lights.Children.Add(new AmbientLight(Color.FromRgb(80, 80, 80)));
        lights.Children.Add(new DirectionalLight(Colors.White, new Vector3D(0, -1, -2)));
        Window.SceneViewport.Children.Add(new ModelVisual3D { Content = lights });
        Window.SceneViewport.Children.Add(new ModelVisual3D
        {
            Content = new GeometryModel3D(mesh, material) { BackMaterial = material, Transform = new RotateTransform3D(Rotation) },
        });
        Window.SceneViewport.Camera = new PerspectiveCamera
        {
            Position = new(0, 0, 6), LookDirection = new(0, 0, -6), UpDirection = new(0, 1, 0),
            FieldOfView = 45, NearPlaneDistance = 0.1, FarPlaneDistance = 100,
        };
        var root = new Grid { Margin = new(18) };
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.Children.Add(new TextBlock { Text = "Actual generated SDK startup · native media and animated 3D", FontSize = 24, Foreground = Brushes.Black });
        var surfaces = new Grid { Margin = new(0, 12, 0, 12) };
        surfaces.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        surfaces.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        surfaces.Children.Add(new Border { Background = Brushes.Black, Child = Window.MediaControl, Margin = new(0, 0, 8, 0) });
        var viewport = new Border { Background = new SolidColorBrush(Color.FromRgb(18, 25, 42)), Child = Window.SceneViewport };
        Grid.SetColumn(viewport, 1);
        surfaces.Children.Add(viewport);
        Grid.SetRow(surfaces, 1);
        root.Children.Add(surfaces);
        Grid.SetRow(Status, 2);
        root.Children.Add(Status);
        Window.Content = root;
        Window.Title = "RPF actual SDK native media + viewport fixture";
        Window.Width = 1060;
        Window.Height = 620;
        Window.Closed += (_, _) => Rotation.BeginAnimation(AxisAngleRotation3D.AngleProperty, null);
    }

    /// <summary>Starts an actual bounded-angle repeat animation through the existing genuine animation API.</summary>
    internal void Animate() => Rotation.BeginAnimation(AxisAngleRotation3D.AngleProperty,
        new DoubleAnimation { From = -25, To = 25, Duration = new(TimeSpan.FromSeconds(2)), RepeatBehavior = RepeatBehavior.Forever });
}
