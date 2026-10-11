// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Viewport3DParitySample;

/// <summary>Runs deterministic transform, camera, material and picking checks over one shared scene.</summary>
public partial class MainWindow : Window
{
    /// <summary>The tolerance used for deterministic floating-point comparisons.</summary>
    private const double Epsilon = 1e-6;

    /// <summary>The horizontal displacement used to move the near cube away from the center ray.</summary>
    private const double MovedOffset = -2.75;

    /// <summary>The rotation applied during the transform mutation stage.</summary>
    private const double RotationAngle = 28;

    /// <summary>The orthographic camera position on the Z axis.</summary>
    private const double CameraPositionZ = 10;

    /// <summary>The orthographic camera look-vector Z component.</summary>
    private const double CameraLookZ = -10;

    /// <summary>The orthographic camera width.</summary>
    private const double OrthographicWidth = 7;

    /// <summary>The far cube depth offset.</summary>
    private const double FarDepthOffset = -3;

    /// <summary>The multiplier used to locate the viewport center.</summary>
    private const double CenterFraction = 0.5;

    /// <summary>The red component of the mutated material color.</summary>
    private const byte MutatedRed = 142;

    /// <summary>The green component of the mutated material color.</summary>
    private const byte MutatedGreen = 78;

    /// <summary>The blue component of the mutated material color.</summary>
    private const byte MutatedBlue = 198;

    /// <summary>The rotation applied to the near cube.</summary>
    private AxisAngleRotation3D _nearRotation = null!;

    /// <summary>The translation applied to the near cube.</summary>
    private TranslateTransform3D _nearOffset = null!;

    /// <summary>The mutable brush cloned from the near material resource.</summary>
    private SolidColorBrush _nearBrush = null!;

    /// <summary>The opaque near material restored after the additive demonstration.</summary>
    private MaterialGroup _nearMaterial = null!;

    /// <summary>Tracks whether the orthographic camera is active.</summary>
    private bool _orthographic;

    /// <summary>Tracks which material layer ordering is displayed on the far cube.</summary>
    private bool _diffuseLast;

    /// <summary>Tracks whether the near cube uses an additive-only material.</summary>
    private bool _additiveNear;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Loaded += WindowLoaded;
        Scene.SizeChanged += SceneSizeChanged;
        ResetScene(updateReceipt: false);
    }

    /// <summary>Returns whether two floating-point values are equal within the sample tolerance.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when the values are within tolerance.</returns>
    private static bool NearlyEqual(double left, double right) => Math.Abs(left - right) <= Epsilon;

    /// <summary>Requires a scenario condition to be satisfied.</summary>
    /// <param name="condition">The condition to verify.</param>
    /// <param name="message">The failure message.</param>
    /// <exception cref="InvalidOperationException">Thrown when the condition is false.</exception>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Creates the deterministic orthographic camera used by the scenario.</summary>
    /// <returns>The configured camera.</returns>
    private static OrthographicCamera CreateOrthographicCamera() => new(
        new Point3D(0, 0, CameraPositionZ),
        new Vector3D(0, 0, CameraLookZ),
        new Vector3D(0, 1, 0),
        OrthographicWidth);

    /// <summary>Returns and validates the nearest mesh hit.</summary>
    /// <param name="hits">The depth-ordered mesh hits.</param>
    /// <param name="expectedVisual">The visual expected to win the depth test.</param>
    /// <param name="expectedModel">The model expected to win the depth test.</param>
    /// <returns>The validated nearest hit.</returns>
    private static RayMeshGeometry3DHitTestResult RequireFirstHit(
        List<RayMeshGeometry3DHitTestResult> hits,
        ModelVisual3D expectedVisual,
        GeometryModel3D expectedModel)
    {
        Require(hits.Count > 0, "The arranged viewport returned no mesh hit.");
        var first = hits[0];
        Require(ReferenceEquals(first.VisualHit, expectedVisual), "The nearest hit visual did not match the expected depth winner.");
        Require(ReferenceEquals(first.ModelHit, expectedModel), "The nearest hit model did not match the expected depth winner.");
        Require(ReferenceEquals(first.MeshHit, expectedModel.Geometry), "The nearest hit did not retain the shared mesh identity.");
        Require(
            double.IsFinite(first.DistanceToRayOrigin) && first.DistanceToRayOrigin >= 0,
            "The nearest hit distance was not finite and non-negative.");
        return first;
    }

    /// <summary>Formats one deterministic mesh-hit receipt.</summary>
    /// <param name="label">The scenario label.</param>
    /// <param name="hit">The nearest hit.</param>
    /// <param name="hitCount">The total hit count.</param>
    /// <returns>The invariant receipt text.</returns>
    private static string FormatHit(string label, RayMeshGeometry3DHitTestResult hit, int hitCount) => string.Join(
        "; ",
        string.Create(CultureInfo.InvariantCulture, $"{label}: hits={hitCount}"),
        string.Create(CultureInfo.InvariantCulture, $"distance={hit.DistanceToRayOrigin:F3}"),
        string.Create(CultureInfo.InvariantCulture, $"triangle={hit.VertexIndex1},{hit.VertexIndex2},{hit.VertexIndex3}"),
        string.Create(
            CultureInfo.InvariantCulture,
            $"weights={hit.VertexWeight1:F3},{hit.VertexWeight2:F3},{hit.VertexWeight3:F3}"),
        string.Create(CultureInfo.InvariantCulture, $"point={hit.PointHit}"));

    /// <summary>Evaluates the initial scene once layout has completed.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void WindowLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= WindowLoaded;
        EvaluateInitialStateWhenArranged();
    }

    /// <summary>Waits for a non-empty viewport before computing the initial center ray.</summary>
    /// <param name="sender">The viewport.</param>
    /// <param name="args">The size change.</param>
    private void SceneSizeChanged(object sender, SizeChangedEventArgs args) => EvaluateInitialStateWhenArranged();

    /// <summary>Evaluates the initial scene once layout has supplied a usable viewport.</summary>
    private void EvaluateInitialStateWhenArranged()
    {
        if (!IsLoaded || Scene.ActualWidth <= 0 || Scene.ActualHeight <= 0)
        {
            return;
        }

        Scene.SizeChanged -= SceneSizeChanged;
        EvaluateInitialState();
    }

    /// <summary>Checks the initial perspective depth ordering.</summary>
    private void EvaluateInitialState()
    {
        try
        {
            var hits = PickAtCenter();
            var first = RequireFirstHit(hits, NearVisual, NearModel);
            Status.Text = "Initial perspective depth pick: PASS";
            Receipt.Text = FormatHit("Near cube wins the center ray", first, hits.Count);
        }
        catch (Exception error)
        {
            ReportFailure("Initial perspective depth pick", error);
        }
    }

    /// <summary>Runs a projected pick at the viewport center.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void PickCenter(object sender, RoutedEventArgs args)
    {
        try
        {
            var hits = PickAtCenter();
            Require(hits.Count > 0, "The arranged viewport returned no mesh hit.");
            Status.Text = "Projected point picking: PASS";
            Receipt.Text = FormatHit("Center pick", hits[0], hits.Count);
        }
        catch (Exception error)
        {
            ReportFailure("Projected point picking", error);
        }
    }

    /// <summary>Moves and rotates the near cube away from the center ray.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void MoveNearCube(object sender, RoutedEventArgs args)
    {
        _nearRotation.Angle = RotationAngle;
        _nearOffset.OffsetX = MovedOffset;
        Status.Text = "Near cube transform changed; the far cube now owns the center ray.";
        PickCenter(sender, args);
    }

    /// <summary>Mutates the live material brush.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void ChangeMaterial(object sender, RoutedEventArgs args)
    {
        _nearBrush.Color = Color.FromRgb(MutatedRed, MutatedGreen, MutatedBlue);
        Status.Text = "Live diffuse material changed to purple.";
        Receipt.Text = string.Create(
            CultureInfo.InvariantCulture,
            $"Material color={_nearBrush.Color}; shared mesh={ReferenceEquals(NearModel.Geometry, FarModel.Geometry)}");
    }

    /// <summary>Changes the order of repeated emissive layers and an opaque diffuse layer.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void ChangeLayerOrder(object sender, RoutedEventArgs args)
    {
        const byte orangeGreen = 140;
        const byte blueChannel = 139;
        _diffuseLast = !_diffuseLast;
        var layers = new MaterialGroup();
        if (!_diffuseLast)
        {
            layers.Children.Add(new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(byte.MaxValue, orangeGreen, 0))));
        }

        layers.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(0, 0, blueChannel))));
        layers.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(0, 0, blueChannel))));
        if (_diffuseLast)
        {
            layers.Children.Add(new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(byte.MaxValue, orangeGreen, 0))));
        }

        FarModel.Material = layers;
        FarModel.BackMaterial = layers;
        Status.Text = _diffuseLast ? "Far material: emissive, emissive, diffuse." : "Far material: diffuse, emissive, emissive.";
        Receipt.Text = "Repeated layers are rendered in their declared order. Move the near cube to see the far cube.";
    }

    /// <summary>Switches the near cube between its opaque material and an additive emissive material.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void ToggleAdditiveMaterial(object sender, RoutedEventArgs args)
    {
        const byte redChannel = 120;
        _additiveNear = !_additiveNear;
        Material material = _additiveNear
            ? new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(redChannel, 0, 0)))
            : _nearMaterial;
        NearModel.Material = material;
        NearModel.BackMaterial = material;
        Status.Text = _additiveNear ? "Near cube uses additive emissive light." : "Near cube uses its opaque material.";
        Receipt.Text = "With the cubes overlapping, additive light combines with the far cube; moving the near cube reveals its transparent contribution.";
    }

    /// <summary>Switches between perspective and orthographic cameras.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void ToggleCamera(object sender, RoutedEventArgs args)
    {
        _orthographic = !_orthographic;
        Scene.Camera = _orthographic
            ? CreateOrthographicCamera()
            : Perspective;
        Status.Text = $"{(_orthographic ? "Orthographic" : "Perspective")} camera active.";
        PickCenter(sender, args);
    }

    /// <summary>Runs the complete deterministic compatibility scenario.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void RunFullScenario(object sender, RoutedEventArgs args)
    {
        try
        {
            ResetScene(updateReceipt: false);
            var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(Scene, 0);
            var initialHits = PickAtCenter();
            var initial = RequireFirstHit(initialHits, NearVisual, NearModel);
            var weightSum = initial.VertexWeight1 + initial.VertexWeight2 + initial.VertexWeight3;
            var barycentric = NearlyEqual(weightSum, 1) &&
                              initial.VertexWeight1 >= -Epsilon &&
                              initial.VertexWeight2 >= -Epsilon &&
                              initial.VertexWeight3 >= -Epsilon;
            var ancestry = ReferenceEquals(VisualTreeHelper.GetParent(NearVisual), bridge) &&
                           ReferenceEquals(VisualTreeHelper.GetParent(FarVisual), bridge) &&
                           NearVisual.IsDescendantOf(bridge);
            var named = ReferenceEquals(FindName(nameof(Scene)), Scene) &&
                        ReferenceEquals(FindName(nameof(NearVisual)), NearVisual) &&
                        ReferenceEquals(FindName(nameof(NearModel)), NearModel);
            var sharedMesh = ReferenceEquals(NearModel.Geometry, FarModel.Geometry);
            var origin = NearVisual.Transform.Transform(default(Point3D));
            Require(origin == default(Point3D), "The initial composed visual transform did not preserve the origin.");

            var mutatedColor = Color.FromRgb(MutatedRed, MutatedGreen, MutatedBlue);
            _nearBrush.Color = mutatedColor;
            var material = _nearBrush.Color == mutatedColor &&
                           ReferenceEquals(NearModel.Material, NearModel.BackMaterial);
            _nearRotation.Angle = RotationAngle;
            _nearOffset.OffsetX = MovedOffset;
            var movedHits = PickAtCenter();
            _ = RequireFirstHit(movedHits, FarVisual, FarModel);

            _orthographic = true;
            Scene.Camera = CreateOrthographicCamera();
            var orthographicHits = PickAtCenter();
            _ = RequireFirstHit(orthographicHits, FarVisual, FarModel);

            Require(barycentric, "The nearest hit did not retain valid barycentric weights.");
            Require(ancestry, "The Viewport3D visual bridge did not own both model visuals.");
            Require(named, "The generated namescope did not retain the typed scene names.");
            Require(sharedMesh, "The StaticResource mesh was not shared by both models.");
            Require(material, "The cloned live front/back material did not retain identity and mutation.");

            Status.Text = "Full transform, camera, material, ancestry, and picking scenario: PASS";
            Receipt.Text = string.Join(
                " | ",
                "near-first=True",
                "moved-far-first=True",
                "orthographic-far-first=True",
                string.Create(CultureInfo.InvariantCulture, $"barycentric={barycentric}"),
                string.Create(CultureInfo.InvariantCulture, $"ancestry={ancestry}"),
                string.Create(CultureInfo.InvariantCulture, $"named={named}"),
                string.Create(CultureInfo.InvariantCulture, $"shared-mesh={sharedMesh}"),
                string.Create(CultureInfo.InvariantCulture, $"material={material}"));
        }
        catch (Exception error)
        {
            ReportFailure("Full transform, camera, material, ancestry, and picking scenario", error);
        }
    }

    /// <summary>Restores the initial scene.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The routed event data.</param>
    private void Reset(object sender, RoutedEventArgs args) => ResetScene(updateReceipt: true);

    /// <summary>Restores camera, transforms, and the mutable material.</summary>
    /// <param name="updateReceipt">Whether to update the displayed receipt.</param>
    private void ResetScene(bool updateReceipt)
    {
        _orthographic = false;
        Scene.Camera = Perspective;
        _nearRotation = new(new Vector3D(0, 1, 0), 0);
        _nearOffset = new();
        var nearTransform = new Transform3DGroup();
        nearTransform.Children.Add(new RotateTransform3D(_nearRotation));
        nearTransform.Children.Add(_nearOffset);
        NearVisual.Transform = nearTransform;
        FarVisual.Transform = new TranslateTransform3D(0, 0, FarDepthOffset);
        _diffuseLast = false;
        FarModel.Material = (MaterialGroup)Resources["FarMaterial"];
        FarModel.BackMaterial = FarModel.Material;

        var material = ((MaterialGroup)Resources["NearMaterial"]).Clone();
        _nearMaterial = material;
        _additiveNear = false;
        NearModel.Material = material;
        NearModel.BackMaterial = material;
        _nearBrush = (SolidColorBrush)((DiffuseMaterial)material.Children[0]).Brush;
        if (!updateReceipt)
        {
            return;
        }

        Status.Text = "Scene reset to the initial perspective depth stack.";
        Receipt.Text = "Near and far cubes share one indexed mesh; the near cube owns the center ray.";
    }

    /// <summary>Returns all mesh hits produced by the viewport center point.</summary>
    /// <returns>The depth-ordered mesh hits.</returns>
    private List<RayMeshGeometry3DHitTestResult> PickAtCenter()
    {
        List<RayMeshGeometry3DHitTestResult> hits = [];
        VisualTreeHelper.HitTest(
            Scene,
            null,
            result =>
            {
                if (result is RayMeshGeometry3DHitTestResult mesh)
                {
                    hits.Add(mesh);
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new Point(
                Scene.ActualWidth * CenterFraction,
                Scene.ActualHeight * CenterFraction)));
        return hits;
    }

    /// <summary>Displays a scenario failure without terminating the interactive sample.</summary>
    /// <param name="scenario">The scenario label.</param>
    /// <param name="error">The failure.</param>
    private void ReportFailure(string scenario, Exception error)
    {
        Status.Text = $"{scenario}: FAIL";
        Receipt.Text = $"{error.GetType().Name}: {error.Message}";
    }
}
