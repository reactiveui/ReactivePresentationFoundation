// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the native WPF 3D ancestry transform results.</summary>
[TUnit.Core.Executors.STAThreadExecutor]
public sealed class Visual3DTransformResultOracleTests
{
    /// <summary>Checks that ancestry transforms are frozen snapshots of the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestryTransformsAreFrozenSnapshots()
    {
        var root = new ModelVisual3D();
        var translation = new TranslateTransform3D(1, 1, 1);
        var child = new ModelVisual3D { Transform = translation };
        root.Children.Add(child);
        var forward = child.TransformToAncestor(root);
        var reverse = root.TransformToDescendant(child);
        var point = new Point3D(0, 0, 0);

        await Assert.That(forward.IsFrozen).IsTrue();
        await Assert.That(reverse!.IsFrozen).IsTrue();
        await Assert.That(forward.Transform(point)).IsEqualTo(new(1, 1, 1));
        await Assert.That(reverse.Transform(point)).IsEqualTo(new(-1, -1, -1));
        translation.OffsetX = 0;
        await Assert.That(forward.Transform(point)).IsEqualTo(new(1, 1, 1));
        await Assert.That(reverse.Transform(point)).IsEqualTo(new(-1, -1, -1));
        await Assert.That(child.TransformToAncestor(root).Transform(point)).IsEqualTo(new(0, 1, 1));
    }

    /// <summary>Checks self and untransformed parent results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityTransformsAreFrozen()
    {
        var root = new ModelVisual3D();
        var child = new ModelVisual3D();
        root.Children.Add(child);
        var point = new Point3D(0, 0, 0);
        var selfForward = child.TransformToAncestor(child);
        var selfReverse = child.TransformToDescendant(child);
        var parentForward = child.TransformToAncestor(root);
        var parentReverse = root.TransformToDescendant(child);

        await Assert.That(selfForward.IsFrozen).IsTrue();
        await Assert.That(selfReverse!.IsFrozen).IsTrue();
        await Assert.That(parentForward.IsFrozen).IsTrue();
        await Assert.That(parentReverse!.IsFrozen).IsTrue();
        await Assert.That(selfForward.Transform(point)).IsEqualTo(point);
        await Assert.That(selfReverse.Transform(point)).IsEqualTo(point);
        await Assert.That(parentForward.Transform(point)).IsEqualTo(point);
        await Assert.That(parentReverse.Transform(point)).IsEqualTo(point);
    }

    /// <summary>Checks inversion failure for a singular descendant transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingularTransformCannotBeInverted()
    {
        var root = new ModelVisual3D();
        var child = new ModelVisual3D { Transform = new ScaleTransform3D(0, 1, 1) };
        root.Children.Add(child);
        var forward = child.TransformToAncestor(root);
        var reverse = root.TransformToDescendant(child);

        await Assert.That(forward.IsFrozen).IsTrue();
        await Assert.That(forward.Transform(new(1, 1, 1))).IsEqualTo(new(0, 1, 1));
        await Assert.That(reverse).IsNull();
    }
}
