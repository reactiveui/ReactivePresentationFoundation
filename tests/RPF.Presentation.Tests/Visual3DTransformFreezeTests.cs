// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime of transforms between three-dimensional visuals.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Visual3DTransformFreezeTests
{
    /// <summary>Checks that ancestor and descendant transforms are frozen snapshots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformBetweenVisualsReturnsFrozenSnapshots()
    {
        const double x = 2;
        const double y = 3;
        const double z = 4;
        const double changedX = 10;
        var root = new ModelVisual3D();
        var translation = new TranslateTransform3D(x, y, z);
        var child = new ModelVisual3D { Transform = translation };
        root.Children.Add(child);

        var toAncestor = child.TransformToAncestor(root);
        var toDescendant = root.TransformToDescendant(child)!;
        translation.OffsetX = changedX;

        Point3D origin = default;
        Point3D expectedAncestor = new(x, y, z);
        Point3D expectedDescendant = new(-x, -y, -z);

        await Assert.That(toAncestor.IsFrozen).IsTrue();
        await Assert.That(toDescendant.IsFrozen).IsTrue();
        await Assert.That(toAncestor.Transform(origin)).IsEqualTo(expectedAncestor);
        await Assert.That(toDescendant.Transform(origin)).IsEqualTo(expectedDescendant);
        await Assert.That(() => ((MatrixTransform3D)toAncestor).Matrix = Matrix3D.Identity).Throws<InvalidOperationException>();
        await Assert.That(() => ((MatrixTransform3D)toDescendant).Matrix = Matrix3D.Identity).Throws<InvalidOperationException>();
    }

    /// <summary>Checks frozen self transforms and a non-invertible descendant transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformBetweenVisualsHandlesSelfAndSingularMatrix()
    {
        var root = new ModelVisual3D();
        var child = new ModelVisual3D { Transform = new ScaleTransform3D(0, 1, 1) };
        root.Children.Add(child);

        var selfAncestor = root.TransformToAncestor(root);
        var selfDescendant = root.TransformToDescendant(root)!;
        var singularAncestor = child.TransformToAncestor(root);
        var singularDescendant = root.TransformToDescendant(child);
        Point3D point = new(1, 1, 1);

        await Assert.That(selfAncestor.IsFrozen).IsTrue();
        await Assert.That(selfDescendant.IsFrozen).IsTrue();
        await Assert.That(selfAncestor.Transform(point)).IsEqualTo(point);
        await Assert.That(selfDescendant.Transform(point)).IsEqualTo(point);
        await Assert.That(singularAncestor.IsFrozen).IsTrue();
        await Assert.That(singularDescendant).IsNull();
    }
}
