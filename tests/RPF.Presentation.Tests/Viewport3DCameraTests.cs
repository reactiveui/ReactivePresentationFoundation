// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the camera dependency property of the viewport visual and control.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Viewport3DCameraTests
{
    /// <summary>Checks the standalone visual's shared frozen camera and the restoration of its default after clearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualCameraSharesFrozenMetadataDefaultAndRestoresItAfterClearing()
    {
        const double DefaultFieldOfView = 45;
        const double DefaultNearPlaneDistance = 0.125;
        var viewport = new Viewport3DVisual();
        var property = Viewport3DVisual.CameraProperty;
        var camera = (PerspectiveCamera)property.GetMetadata(typeof(Viewport3DVisual)).DefaultValue!;
        var initial = viewport.Camera;
        var initialLocal = viewport.ReadLocalValue(property);
        var other = new Viewport3DVisual().Camera;
        viewport.Camera = null;
        var assigned = viewport.Camera;
        var assignedLocal = viewport.ReadLocalValue(property);
        viewport.ClearValue(property);
        var cleared = viewport.Camera;
        var clearedLocal = viewport.ReadLocalValue(property);

        await Assert.That(initial).IsSameReferenceAs(camera);
        await Assert.That(other).IsSameReferenceAs(camera);
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(camera.IsFrozen).IsTrue();
        await Assert.That(camera.Dispatcher).IsNull();
        await Assert.That(camera.Position).IsEqualTo(default(Point3D));
        await Assert.That(camera.LookDirection).IsEqualTo(new(0, 0, -1));
        await Assert.That(camera.UpDirection).IsEqualTo(new(0, 1, 0));
        await Assert.That(camera.FieldOfView).IsEqualTo(DefaultFieldOfView);
        await Assert.That(camera.NearPlaneDistance).IsEqualTo(DefaultNearPlaneDistance);
        await Assert.That(camera.FarPlaneDistance).IsEqualTo(double.PositiveInfinity);
        await Assert.That(camera.Transform).IsSameReferenceAs(Transform3D.Identity);
        await Assert.That(assigned).IsNull();
        await Assert.That(assignedLocal).IsNull();
        await Assert.That(cleared).IsSameReferenceAs(camera);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Checks that control and bridge start with separate defaults and changes to the control are forwarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlCameraUsesSeparateMetadataAndForwardsLocalChangesToBridge()
    {
        var control = new Viewport3D();
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(control, 0);
        var property = Viewport3D.CameraProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Viewport3D));
        var camera = (PerspectiveCamera)metadata.DefaultValue!;
        var bridgeCamera = (PerspectiveCamera)property.GetMetadata(typeof(Viewport3DVisual)).DefaultValue!;
        var initial = control.Camera;
        var initialLocal = control.ReadLocalValue(property);
        var initialBridge = bridge.Camera;
        var initialBridgeLocal = bridge.ReadLocalValue(property);
        var other = new Viewport3D().Camera;
        control.Camera = null;
        var assigned = control.Camera;
        var assignedBridge = bridge.Camera;
        var assignedBridgeLocal = bridge.ReadLocalValue(property);
        control.ClearValue(property);
        var cleared = control.Camera;
        var clearedLocal = control.ReadLocalValue(property);
        var clearedBridge = bridge.Camera;
        var clearedBridgeLocal = bridge.ReadLocalValue(property);

        await Assert.That(property).IsSameReferenceAs(Viewport3DVisual.CameraProperty);
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(camera.IsFrozen).IsTrue();
        await Assert.That(initial).IsSameReferenceAs(camera);
        await Assert.That(other).IsSameReferenceAs(camera);
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(ReferenceEquals(camera, bridgeCamera)).IsFalse();
        await Assert.That(initialBridge).IsSameReferenceAs(bridgeCamera);
        await Assert.That(initialBridgeLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(assigned).IsNull();
        await Assert.That(assignedBridge).IsNull();
        await Assert.That(assignedBridgeLocal).IsNull();
        await Assert.That(cleared).IsSameReferenceAs(camera);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(clearedBridge).IsSameReferenceAs(camera);
        await Assert.That(clearedBridgeLocal).IsSameReferenceAs(camera);
    }

    /// <summary>Checks that a mutable control camera's subproperty change leaves an independently assigned bridge camera in place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlCameraMutationPreservesAnIndependentlyAssignedBridgeCamera()
    {
        var camera = new PerspectiveCamera();
        var control = new Viewport3D { Camera = camera };
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(control, 0);
        var initialBridge = bridge.Camera;
        var replacement = new OrthographicCamera();
        bridge.Camera = replacement;
        camera.Position = new(0, 0, 1);
        var mutatedBridge = bridge.Camera;

        await Assert.That(initialBridge).IsSameReferenceAs(camera);
        await Assert.That(mutatedBridge).IsSameReferenceAs(replacement);
    }

    /// <summary>Checks that the control remains the camera's binding mentor when it forwards the camera to its bridge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlCameraBindingUsesControlDataContextAfterForwardingToBridge()
    {
        const double InitialFieldOfView = 37;
        const double ChangedFieldOfView = 52;
        var camera = new PerspectiveCamera();
        var control = new Viewport3D { DataContext = InitialFieldOfView, Camera = camera };
        _ = BindingOperations.SetBinding(camera, PerspectiveCamera.FieldOfViewProperty, new Binding { Mode = BindingMode.OneWay });
        var initial = camera.FieldOfView;
        control.DataContext = ChangedFieldOfView;
        var changed = camera.FieldOfView;

        await Assert.That(initial).IsEqualTo(InitialFieldOfView);
        await Assert.That(changed).IsEqualTo(ChangedFieldOfView);
    }

    /// <summary>Checks that the default camera picks a visible triangle and that an explicit null camera disables picking.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultCameraPicksSceneAndClearingNullRestoresPicking()
    {
        const int ViewportExtent = 100;
        const int ViewportCenter = 50;
        const int TriangleDepth = -2;
        const int LastVertexIndex = 2;
        var viewport = new Viewport3DVisual { Viewport = new(0, 0, ViewportExtent, ViewportExtent) };
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-1, -1, TriangleDepth), new(1, -1, TriangleDepth), new(0, 1, TriangleDepth) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertexIndex },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red)) });
        var point = new Point(ViewportCenter, ViewportCenter);
        var initial = viewport.HitTest(point);
        viewport.Camera = null;
        var withoutCamera = viewport.HitTest(point);
        viewport.ClearValue(Viewport3DVisual.CameraProperty);
        var restored = viewport.HitTest(point);

        await Assert.That(initial).IsNotNull();
        await Assert.That(withoutCamera).IsNull();
        await Assert.That(restored).IsNotNull();
    }

    /// <summary>Checks that the shared default is readable across threads while the viewport retains thread affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultCameraIsReadableOnAnotherThreadAndViewportIsDispatcherBound()
    {
        var viewport = new Viewport3DVisual();
        var camera = (PerspectiveCamera)viewport.Camera!;
        var completion = new TaskCompletionSource<(Camera? Other, Point3D Position, Exception? ViewportReadFailure)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                var other = new Viewport3DVisual().Camera;
                var position = camera.Position;
                Exception? failure = null;
                try
                {
                    _ = viewport.Camera;
                }
                catch (InvalidOperationException exception)
                {
                    failure = exception;
                }

                completion.SetResult((other, position, failure));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        var result = await completion.Task;

        await Assert.That(result.Other).IsSameReferenceAs(camera);
        await Assert.That(result.Position).IsEqualTo(default(Point3D));
        await Assert.That(result.ViewportReadFailure).IsNotNull();
    }
}
