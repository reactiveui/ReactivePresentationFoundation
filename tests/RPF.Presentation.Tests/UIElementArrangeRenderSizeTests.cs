// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the native publication point for an element's arranged render size.</summary>
public sealed class UIElementArrangeRenderSizeTests
{
    /// <summary>The first accepted slot.</summary>
    private static readonly Size FirstSize = new(80, 40);

    /// <summary>The next requested slot.</summary>
    private static readonly Size NextSize = new(150, 70);

    /// <summary>The available measurement constraint.</summary>
    private static readonly Size Constraint = new(200, 100);

    /// <summary>Keeps the previous render size during the callback and after a failure.</summary>
    /// <param name="warm">Whether a prior arrangement was accepted.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedArrangeRetainsPreviousRenderSize(bool warm)
    {
        var element = new Probe();
        element.Measure(Constraint);
        if (warm)
        {
            element.Arrange(new(default(Point), FirstSize));
        }

        var previous = warm ? FirstSize : default;
        element.Fail = true;
        element.InvalidateArrange();
        var failure = await Assert.That(() => element.Arrange(new(default(Point), NextSize))).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(element.Failure);
        await Assert.That(element.During).IsEqualTo(previous);
        await Assert.That(element.RenderSize).IsEqualTo(previous);
        await Assert.That(element.IsArrangeValid).IsFalse();
        element.Fail = false;
        element.Arrange(new(default(Point), NextSize));
        await Assert.That(element.During).IsEqualTo(previous);
        await Assert.That(element.RenderSize).IsEqualTo(NextSize);
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Preserves a returned size equal to the previous size even when the new slot differs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptedOverrideMayReturnPreviousRenderSize()
    {
        var element = new Probe();
        element.Measure(Constraint);
        element.Arrange(new(default(Point), FirstSize));
        element.Result = FirstSize;
        element.Arrange(new(default(Point), NextSize));
        await Assert.That(element.During).IsEqualTo(FirstSize);
        await Assert.That(element.RenderSize).IsEqualTo(FirstSize);
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Observes the public render size from a native-style arrange override.</summary>
    private sealed class Probe : FrameworkElement
    {
        /// <summary>The desired content size.</summary>
        private static readonly Size Desired = new(20, 10);

        /// <summary>Gets the failure instance used by the callback.</summary>
        internal InvalidOperationException Failure { get; } = new("arrange failure");

        /// <summary>Gets or sets whether the callback throws.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets the render size observed during the callback.</summary>
        internal Size During { get; private set; }

        /// <summary>Gets or sets the optional callback result.</summary>
        internal Size? Result { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => Desired;

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            During = RenderSize;
            if (Fail)
            {
                throw Failure;
            }

            return Result ?? finalSize;
        }
    }
}
