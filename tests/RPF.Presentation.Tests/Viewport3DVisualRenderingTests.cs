// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies how the retained viewport handles rectangles without drawable area.</summary>
public sealed class Viewport3DVisualRenderingTests
{
    /// <summary>Checks that an undrawable viewport retires its target and can draw again after resizing.</summary>
    /// <param name="empty">Whether to use the empty sentinel or an infinite width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task UndrawableViewportRetiresAndCanResumeRendering(bool empty)
    {
        const int ViewportExtent = 100;
        const int ViewportCenter = 50;
        const int TriangleExtent = 2;
        const int LastVertexIndex = 2;
        const double TriangleDepth = 0.5;

        var drawable = new Rect(0, 0, ViewportExtent, ViewportExtent);
        var camera = new MatrixCamera(Matrix3D.Identity, Matrix3D.Identity);
        var viewport = new Viewport3DVisual { Camera = camera, Viewport = drawable };
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection { new(-TriangleExtent, -1, TriangleDepth), new(0, TriangleExtent, TriangleDepth), new(TriangleExtent, -1, TriangleDepth) },
            TriangleIndices = new Int32Collection { 0, 1, LastVertexIndex },
        };
        viewport.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red)) });
        var point = new Point(ViewportCenter, ViewportCenter);
        using var before = new DrawingRecorder();
        viewport.RenderDrawing(before);
        var source = ((ViewportDrawCommand)before.Commands[0]).Source;
        var prepared = source.Prepare(1, 1);
        var initialHit = viewport.HitTest(point);
        var retired = 0;
        source.TargetRetired += (_, _) => retired++;

        viewport.Viewport = empty ? Rect.Empty : new(0, 0, double.PositiveInfinity, ViewportExtent);
        using var after = new DrawingRecorder();
        viewport.RenderDrawing(after);
        var unavailable = source.Prepare(1, 1);
        var bounds = viewport.ContentBounds;
        var hit = viewport.HitTest(point);

        viewport.Viewport = drawable;
        var recovered = source.Prepare(1, 1);
        var recoveredHit = viewport.HitTest(point);

        await Assert.That(prepared).IsNotNull();
        await Assert.That(initialHit).IsNotNull();
        await Assert.That(retired).IsEqualTo(1);
        await Assert.That(after.Commands.Count).IsEqualTo(0);
        await Assert.That(unavailable).IsNull();
        await Assert.That(bounds).IsEqualTo(Rect.Empty);
        await Assert.That(hit).IsNull();
        await Assert.That(recovered).IsNotNull();
        await Assert.That(recoveredHit).IsNotNull();
    }
}
