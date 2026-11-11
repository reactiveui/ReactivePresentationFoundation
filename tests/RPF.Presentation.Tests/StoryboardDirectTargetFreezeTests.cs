// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
#if WINDOWS
using TUnit.Core.Executors;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit storyboard targets against native WPF's special freeze contract.</summary>
#if WINDOWS
[STAThreadExecutor]
#endif
public sealed class StoryboardDirectTargetFreezeTests
{
    /// <summary>An ordinary reference property without storyboard target semantics.</summary>
    private static readonly DependencyProperty OrdinaryTargetProperty = DependencyProperty.RegisterAttached("OrdinaryTarget", typeof(DependencyObject), typeof(StoryboardDirectTargetFreezeTests));

    /// <summary>Explicit targets retain their identity on frozen timeline snapshots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTargetRetainsIdentityAndPermitsFrozenSnapshot()
    {
        var target = new Border();
        var animation = new DoubleAnimation();
        animation.SetValue(Storyboard.TargetProperty, target);
        var canFreeze = animation.CanFreeze;
        var frozen = (DoubleAnimation)animation.GetCurrentValueAsFrozen();
        var retained = Storyboard.GetTarget(frozen);
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(retained, target)).IsTrue();
        await Assert.That(Storyboard.TargetProperty.PropertyType).IsEqualTo(typeof(DependencyObject));
        GC.KeepAlive(target);
    }

    /// <summary>An ordinary live dispatcher reference must still prevent freezing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryReferenceStillPreventsFrozenSnapshot()
    {
        var animation = new DoubleAnimation();
        animation.SetValue(OrdinaryTargetProperty, new Border());
        var canFreeze = animation.CanFreeze;
        await Assert.That(canFreeze).IsFalse();
    }

    /// <summary>Target Freezables are copied but remain mutable even on frozen timeline copies.</summary>
    /// <param name="current">Whether to copy current values.</param>
    /// <param name="frozen">Whether to freeze the timeline copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MutableFreezableTargetIsCopiedWithoutBeingFrozen(bool current, bool frozen)
    {
        var target = new SolidColorBrush(Colors.Red);
        var animation = new DoubleAnimation();
        Storyboard.SetTarget(animation, target);
        var copy = (current, frozen) switch
        {
            (false, false) => animation.Clone(),
            (false, true) => animation.GetAsFrozen(),
            (true, false) => animation.CloneCurrentValue(),
            _ => animation.GetCurrentValueAsFrozen(),
        };
        var copiedTarget = (SolidColorBrush)Storyboard.GetTarget(copy)!;
        copiedTarget.Color = Colors.Blue;
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(ReferenceEquals(copiedTarget, target)).IsFalse();
        await Assert.That(copiedTarget.IsFrozen).IsFalse();
        await Assert.That(target.IsFrozen).IsFalse();
        await Assert.That(copiedTarget.Color).IsEqualTo(Colors.Blue);
        await Assert.That(target.Color).IsEqualTo(Colors.Red);
    }

    /// <summary>A dependency-property accessor parameter drives a direct target's actual value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectTargetParameterizedPropertyPathDrivesOpacity()
    {
        const int MidpointMilliseconds = 500;
        const double MidpointOpacity = 0.5;
        var target = new Border();
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1));
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new(UIElement.OpacityProperty));
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin(target, true);
        storyboard.SeekAlignedToLastTick(target, TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
        var opacity = target.Opacity;
        storyboard.Remove(target);
        target.BeginAnimation(UIElement.OpacityProperty, null);
        await Assert.That(opacity).IsEqualTo(MidpointOpacity);
    }

    /// <summary>Mutated accessor parameters cannot silently animate a different property.</summary>
    /// <param name="missing">Whether to remove the parameter instead of replacing its type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidAccessorParameterRejectsPlayback(bool missing)
    {
        var target = new Border();
        var path = new PropertyPath(UIElement.OpacityProperty);
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1));
        Storyboard.SetTargetProperty(animation, path);
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        Exception? failure = null;
        try
        {
            if (missing)
            {
                path.PathParameters.Clear();
            }
            else
            {
                path.PathParameters[0] = new();
            }

            storyboard.Begin(target, true);
        }
        catch (Exception error)
        {
            failure = error;
        }
        finally
        {
            storyboard.Remove(target);
            target.BeginAnimation(UIElement.OpacityProperty, null);
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }
}
