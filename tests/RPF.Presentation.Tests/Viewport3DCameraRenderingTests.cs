// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies that camera defaults and changes reach retained viewport rendering.</summary>
public sealed class Viewport3DCameraRenderingTests
{
    /// <summary>Checks that a local null camera retires the target and clearing the value reuses the scene with its default camera.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCameraRetiresTargetAndClearingItRestoresRendering()
    {
        const int ViewportExtent = 100;
        var viewport = new Viewport3DVisual { Viewport = new(0, 0, ViewportExtent, ViewportExtent) };
        using var before = new DrawingRecorder();
        viewport.RenderDrawing(before);
        var source = ((ViewportDrawCommand)before.Commands[0]).Source;
        var prepared = source.Prepare(1, 1)!;
        var retired = 0;
        source.TargetRetired += (_, _) => retired++;

        viewport.Camera = null;
        using var after = new DrawingRecorder();
        viewport.RenderDrawing(after);
        var unavailable = source.Prepare(1, 1);

        viewport.ClearValue(Viewport3DVisual.CameraProperty);
        var restored = source.Prepare(1, 1)!;

        await Assert.That(retired).IsEqualTo(1);
        await Assert.That(after.Commands.Count).IsEqualTo(0);
        await Assert.That(unavailable).IsNull();
        await Assert.That(restored.View).IsEqualTo(prepared.View);
        await Assert.That(restored.Projection).IsEqualTo(prepared.Projection);
        await Assert.That(restored.TargetRevision > prepared.TargetRevision).IsTrue();
    }

    /// <summary>Checks that editing a mutable camera refreshes the prepared view until the default camera is restored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableCameraInvalidatesSceneUntilTheCameraIsCleared()
    {
        const int ViewportExtent = 100;
        var viewport = new Viewport3DVisual { Viewport = new(0, 0, ViewportExtent, ViewportExtent) };
        using var drawing = new DrawingRecorder();
        viewport.RenderDrawing(drawing);
        var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
        var initial = source.Prepare(1, 1)!;

        var camera = new PerspectiveCamera();
        viewport.Camera = camera;
        var assigned = source.Prepare(1, 1)!;
        camera.Position = new(0, 0, 1);
        var changed = source.Prepare(1, 1)!;

        viewport.ClearValue(Viewport3DVisual.CameraProperty);
        var restored = source.Prepare(1, 1)!;
        camera.Position = default;
        var afterFormerCameraChange = source.Prepare(1, 1);

        await Assert.That(assigned.View).IsEqualTo(initial.View);
        await Assert.That(changed.View).IsNotEqualTo(assigned.View);
        await Assert.That(restored.View).IsEqualTo(initial.View);
        await Assert.That(afterFormerCameraChange).IsSameReferenceAs(restored);
    }

    /// <summary>Checks that camera replacement and mutation invalidate the control through the visual bridge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CameraChangesInvalidateControlThroughItsVisualBridge()
    {
        var control = new Viewport3D();
        var invalidations = 0;
        control.Invalidated += (_, _) => invalidations++;

        var camera = new PerspectiveCamera();
        control.Camera = camera;
        var afterReplacement = invalidations;
        camera.Position = new(0, 0, 1);
        var afterMutation = invalidations;

        await Assert.That(afterReplacement > 0).IsTrue();
        await Assert.That(afterMutation > afterReplacement).IsTrue();
    }
}
