// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the special Size conversion, subtraction and markup contracts.</summary>
public sealed class SizeArithmeticParityTests
{
    /// <summary>The larger dimension.</summary>
    private const double Large = 8D;

    /// <summary>The smaller dimension.</summary>
    private const double Small = 2D;

    /// <summary>The repeated sample time.</summary>
    private const double RepeatedTime = 1.5D;

    /// <summary>Checks finite endpoint validation and unvalidated key frame values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyEndpointsAndKeyFramesHaveDistinctValidation()
    {
        var animation = new SizeAnimation();
        await Assert.That(() => animation.To = Size.Empty).Throws<ArgumentException>();
        await Assert.That(() => animation.From = new Size(double.NaN, Small)).Throws<ArgumentException>();
        var frame = new LinearSizeKeyFrame(Size.Empty);
        await Assert.That(frame.Value).IsEqualTo(Size.Empty);
        await Assert.That(frame.InterpolateValue(default, 1D)).IsEqualTo(Size.Empty);
        await Assert.That(new DiscreteSizeKeyFrame().Value).IsEqualTo(default(Size));
    }

    /// <summary>Cumulative subtraction constructs a Size before scaling its vector.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecreasingCumulativeDimensionsRejectNegativeDisplacement()
    {
        var animation = new SizeAnimation(new(Large, Large), new(Small, Small), TimeSpan.FromSeconds(1))
        {
            IsCumulative = true,
            RepeatBehavior = new(Large),
        };
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(RepeatedTime), TimeSeekOrigin.BeginTime);
            await Assert.That(() => animation.GetCurrentValue(default, default, clock)).Throws<ArgumentException>();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Markup wrappers validate arguments before dispatching to virtual methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupProtectedAndInterfaceContractsDiffer()
    {
        var animation = new MarkupProbe();
        await Assert.That(() => animation.Child(null!)).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)animation).AddChild(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => animation.Text(null!)).Throws<InvalidOperationException>();
        await Assert.That(() => animation.Text(" ")).Throws<InvalidOperationException>();
        await Assert.That(() => ((IAddChild)animation).AddText(null!)).Throws<ArgumentNullException>();
        animation.Freeze();
        await Assert.That(() => ((IAddChild)animation).AddChild(null!)).Throws<InvalidOperationException>();
    }

    /// <summary>Exposes the protected markup entry points.</summary>
    private sealed class MarkupProbe : SizeAnimationUsingKeyFrames
    {
        /// <summary>Invokes protected child processing.</summary>
        /// <param name="value">The markup child.</param>
        public void Child(object value) => AddChild(value);

        /// <summary>Invokes protected text processing.</summary>
        /// <param name="value">The markup text.</param>
        public void Text(string value) => AddText(value);
    }
}
