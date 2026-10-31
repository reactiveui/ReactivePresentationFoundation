// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises a window-free object graph of freezable and dependency objects after Native AOT publication.</summary>
public sealed class WindowFreeObjectGraphSmokeTests
{
    /// <summary>The horizontal translation of the first child.</summary>
    private const double TranslateX = 3;

    /// <summary>The vertical translation of the first child.</summary>
    private const double TranslateY = 4;

    /// <summary>The uniform scale of the second child.</summary>
    private const double Scale = 2;

    /// <summary>The number of children in the transform group.</summary>
    private const int ExpectedChildCount = 2;

    /// <summary>Checks that a frozen transform group and its owner property hold their children without a window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformGraphIsBuiltWithoutWindow()
    {
        var group = new TransformGroup();
        group.Children.Add(new TranslateTransform(TranslateX, TranslateY));
        group.Children.Add(new ScaleTransform(Scale, Scale));
        group.Freeze();

        await Assert.That(group.IsFrozen).IsTrue();
        await Assert.That(group.Children.Count).IsEqualTo(ExpectedChildCount);

        var owner = new SmokeOwner { Count = group.Children.Count };
        await Assert.That(owner.Count).IsEqualTo(ExpectedChildCount);
    }
}
