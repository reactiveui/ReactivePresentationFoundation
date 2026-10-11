// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises a window-free transform graph stored through a dependency property in the RPF Native AOT smoke application.</summary>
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

    /// <summary>Checks that a transform group set through a dependency property keeps its children and values without a window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformGraphIsStoredThroughDependencyPropertyWithoutWindow()
    {
        var group = new TransformGroup();
        group.Children.Add(new TranslateTransform(TranslateX, TranslateY));
        group.Children.Add(new ScaleTransform(Scale, Scale));

        var owner = new SmokeOwner { OwnedTransform = group };
        group.Freeze();

        await Assert.That(group.IsFrozen).IsTrue();
        var stored = owner.OwnedTransform as TransformGroup ?? throw new InvalidOperationException("The transform group was not stored.");
        await Assert.That(stored).IsSameReferenceAs(group);
        await Assert.That(stored.IsFrozen).IsTrue();
        await Assert.That(stored.Children.Count).IsEqualTo(ExpectedChildCount);

        var translate = (TranslateTransform)stored.Children[0];
        await Assert.That(translate.X).IsEqualTo(TranslateX);
        await Assert.That(translate.Y).IsEqualTo(TranslateY);

        var scale = (ScaleTransform)stored.Children[1];
        await Assert.That(scale.ScaleX).IsEqualTo(Scale);
        await Assert.That(scale.ScaleY).IsEqualTo(Scale);
    }

    /// <summary>Checks that adding a child to a frozen transform group throws and leaves the group unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingChildAfterFreezeThrowsInvalidOperation()
    {
        var group = new TransformGroup();
        group.Children.Add(new TranslateTransform(TranslateX, TranslateY));
        group.Children.Add(new ScaleTransform(Scale, Scale));
        group.Freeze();

        await Assert.That(() => group.Children.Add(new TranslateTransform())).ThrowsExactly<InvalidOperationException>();
        await Assert.That(group.Children.Count).IsEqualTo(ExpectedChildCount);
    }
}
