// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Media.Tests;

/// <summary>Verifies pointer coordinate conversion through affine visual ancestors.</summary>
public sealed class MouseGeometryTransformTests
{
    /// <summary>The ignored transform on the root visual.</summary>
    private const double RootScale = 10;

    /// <summary>The horizontal scale on each branch.</summary>
    private const double HorizontalScale = 2;

    /// <summary>The vertical scale on the source element.</summary>
    private const double VerticalScale = 3;

    /// <summary>The rotation on the source branch.</summary>
    private static readonly Matrix SourceRotation = new(0, 1, -1, 0, 0, 0);

    /// <summary>The source branch offset.</summary>
    private static readonly Vector SourceOffset = new(20, 30);

    /// <summary>The target branch offset.</summary>
    private static readonly Vector TargetOffset = new(-10, 5);

    /// <summary>The source element's layout allocation.</summary>
    private static readonly Rect SourceRectangle = new(5, 7, 10, 10);

    /// <summary>The target element's layout allocation.</summary>
    private static readonly Rect TargetRectangle = new(1, 2, 10, 10);

    /// <summary>The pointer in source-local coordinates.</summary>
    private static readonly Point SourcePosition = new(2, 3);

    /// <summary>The same pointer in root coordinates.</summary>
    private static readonly Point RootPosition = new(4, 39);

    /// <summary>The same pointer in target-local coordinates.</summary>
    private static readonly Point TargetPosition = new(6, 32);

    /// <summary>Converting through separate branches composes transforms and offsets in order.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertsBetweenRotatedAndScaledVisualBranches()
    {
        ContainerVisual root = new() { Transform = new ScaleTransform(RootScale, RootScale) };
        ContainerVisual sourceBranch = new()
        {
            Transform = new MatrixTransform(SourceRotation),
            Offset = SourceOffset,
        };
        ContainerVisual targetBranch = new()
        {
            Transform = new ScaleTransform(HorizontalScale, 1),
            Offset = TargetOffset,
        };
        UIElement source = new() { LocalTransform = new ScaleTransform(HorizontalScale, VerticalScale) };
        UIElement target = new();
        source.Arrange(SourceRectangle);
        target.Arrange(TargetRectangle);
        _ = root.Children.Add(sourceBranch);
        _ = root.Children.Add(targetBranch);
        _ = sourceBranch.Children.Add(source);
        _ = targetBranch.Children.Add(target);
        var position = SourcePosition;
        await Assert.That(MouseGeometry.ToRoot(source, position)).IsEqualTo(RootPosition);
        await Assert.That(MouseGeometry.Transform(source, position, target)).IsEqualTo(TargetPosition);
        await Assert.That(MouseGeometry.FromRoot(RootPosition, source)).IsEqualTo(position);
    }

    /// <summary>A singular target cannot map a root position back to local coordinates.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SingularTargetReturnsCanonicalDefaultPosition()
    {
        ContainerVisual root = new();
        UIElement target = new() { LocalTransform = new ScaleTransform(0, 1) };
        _ = root.Children.Add(target);
        await Assert.That(MouseGeometry.FromRoot(RootPosition, target)).IsEqualTo(default(Point));
    }
}
