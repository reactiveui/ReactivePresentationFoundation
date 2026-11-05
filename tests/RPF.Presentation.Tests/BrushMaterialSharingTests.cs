// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies shared paint propagates graph changes, deeply clones, freezes and invalidates ordinary UI owners.</summary>
public sealed class BrushMaterialSharingTests
{
    /// <summary>Defines one-half effective animated opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Defines the initial mutable material opacity.</summary>
    private const double MaterialOpacity = 0.75;

    /// <summary>Defines the independently edited clone opacity.</summary>
    private const double CloneOpacity = 0.25;

    /// <summary>Defines the preserved base value under opacity animation.</summary>
    private const double BaseOpacity = 0.8;

    /// <summary>Defines the midpoint of a one-second animation in milliseconds.</summary>
    private const int MidpointMilliseconds = 500;

    /// <summary>Defines a later animation time used to prove copied colors have no clock.</summary>
    private const int LaterMilliseconds = 800;

    /// <summary>Defines the midpoint of an eight-bit red/blue channel interpolation.</summary>
    private const byte MidpointChannel = 128;

    /// <summary>Defines tolerance for double-precision timeline output.</summary>
    private const double AnimationTolerance = 1e-12;

    /// <summary>Checks one brush edit invalidates both material consumers and their common group once.</summary>
    [Test]
    public void SharedBrushInvalidatesEveryMaterialOwnerOnce()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var first = new DiffuseMaterial(brush);
        var second = new EmissiveMaterial(brush);
        var group = new MaterialGroup();
        group.Children.Add(first);
        group.Children.Add(second);
        var firstChanges = new ChangeProbe();
        var secondChanges = new ChangeProbe();
        var groupChanges = new ChangeProbe();
        first.Changed += firstChanges.OnChanged;
        second.Changed += secondChanges.OnChanged;
        group.Changed += groupChanges.OnChanged;
        brush.Color = Colors.Blue;
        Require(firstChanges.Count == 1 && secondChanges.Count == 1, "Both material owners must receive the shared brush change.");
        Require(groupChanges.Count == 1, "The common material group must receive one graph change despite both ownership paths.");
        first.Brush = null!;
        firstChanges.Reset();
        secondChanges.Reset();
        groupChanges.Reset();
        brush.Opacity = HalfOpacity;
        Require(firstChanges.Count == 0, "A replaced paint resource must detach from its old material owner.");
        Require(secondChanges.Count == 1 && groupChanges.Count == 1, "The remaining shared graph must still invalidate.");
    }

    /// <summary>Checks material clones independently copy each mutable brush occurrence, matching WPF.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task MaterialCloneCopiesEachMutableBrushOccurrence()
    {
        var brush = new SolidColorBrush(Colors.Red) { Opacity = MaterialOpacity };
        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(brush));
        group.Children.Add(new EmissiveMaterial(brush));
        var copy = group.Clone();
        var first = ((DiffuseMaterial)copy.Children[0]).Brush;
        var second = ((EmissiveMaterial)copy.Children[1]).Brush;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, brush)).IsFalse();
        await Assert.That(ReferenceEquals(second, brush)).IsFalse();
        ((SolidColorBrush)first).Color = Colors.Blue;
        first.Opacity = CloneOpacity;
        await Assert.That(brush.Color).IsEqualTo(Colors.Red);
        await Assert.That(brush.Opacity).IsEqualTo(MaterialOpacity);
        await Assert.That(((SolidColorBrush)second).Color).IsEqualTo(Colors.Red);
        await Assert.That(second.Opacity).IsEqualTo(MaterialOpacity);
        group.Freeze();
        await Assert.That(group.IsFrozen).IsTrue();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(brush.Dispatcher).IsNull();
        var frozenCopy = (MaterialGroup)group.GetAsFrozen();
        await Assert.That(ReferenceEquals(frozenCopy, group)).IsTrue();
    }

    /// <summary>Checks ordinary dependency-object metadata invalidates live controls after paint subproperty changes.</summary>
    [Test]
    public void BrushSubpropertiesInvalidateOrdinaryControlOwnersAndDetach()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var border = new Border { Background = brush };
        var changes = new ChangeProbe();
        border.Invalidated += changes.OnChanged;
        brush.Color = Colors.Blue;
        Require(changes.Count > 0, "An ordinary UI owner must repaint after its brush changes internally.");
        border.Background = Brushes.White;
        changes.Reset();
        brush.Opacity = HalfOpacity;
        Require(changes.Count == 0, "A replaced Background brush must no longer invalidate the old control owner.");
    }

    /// <summary>Checks opacity clocks affect current paint, cloning variants and freeze eligibility through real timing.</summary>
    [Test]
    public void OpacityClockPreservesBaseCloneAndCurrentCloneSemantics()
    {
        var brush = new SolidColorBrush(Colors.Red) { Opacity = BaseOpacity };
        var animation = new System.Windows.Media.Animation.DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1)));
        var clock = animation.CreateClock();
        try
        {
            brush.ApplyAnimationClock(Brush.OpacityProperty, clock);
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            Require(Math.Abs(brush.Opacity - HalfOpacity) < AnimationTolerance, "Real aligned clock time must produce the midpoint opacity.");
            Require(BrushFreezableTests.ExactStoredDoubleEqual((double)brush.GetAnimationBaseValue(Brush.OpacityProperty)!, BaseOpacity), "Animation must preserve the underlying base opacity.");
            Require(brush.HasAnimatedProperties && !brush.CanFreeze, "An attached clock must keep mutable brush timing alive.");
            var baseCopy = brush.Clone();
            var currentCopy = brush.CloneCurrentValue();
            Require(BrushFreezableTests.ExactStoredDoubleEqual(baseCopy.Opacity, BaseOpacity) && !baseCopy.HasAnimatedProperties, "Base cloning must drop the clock and copy base opacity.");
            Require(Math.Abs(currentCopy.Opacity - HalfOpacity) < AnimationTolerance && !currentCopy.HasAnimatedProperties, "Current cloning must snapshot effective paint without timing.");
            clock.Controller.Remove();
            GradientAnimationClockTests.PumpAnimationTick();
            Require(BrushFreezableTests.ExactStoredDoubleEqual(brush.Opacity, BaseOpacity) && !brush.HasAnimatedProperties, "Removing a clock must restore base paint.");
            brush.Freeze();
            Require(brush.IsFrozen, "Removing timing must permit normal graph freezing.");
        }
        finally
        {
            if (clock.CurrentState != System.Windows.Media.Animation.ClockState.Stopped)
            {
                clock.Controller!.Remove();
                GradientAnimationClockTests.PumpAnimationTick();
            }
        }
    }

    /// <summary>Checks Color is a real typed animated dependency property and current clones retain its effective value.</summary>
    [Test]
    public void ColorClockUsesTypedAnimationStorageAndIndependentCurrentClones()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var animation = new BrushColorAnimationProbe { Duration = new(TimeSpan.FromSeconds(1)) };
        var clock = animation.CreateClock();
        try
        {
            brush.ApplyAnimationClock(SolidColorBrush.ColorProperty, clock);
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            var midpoint = brush.Color;
            Require(midpoint.R == MidpointChannel && midpoint.G == 0 && midpoint.B == MidpointChannel, "The typed Color clock must affect the actual paint DP.");
            var baseCopy = brush.Clone();
            var currentCopy = brush.CloneCurrentValue();
            Require(baseCopy.Color == Colors.Red, "Base cloning must preserve the unanimated Color assignment.");
            Require(currentCopy.Color == midpoint, "Current cloning must capture the animated Color value.");
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(LaterMilliseconds), System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            Require(currentCopy.Color == midpoint, "A current-value clone must not retain the source clock.");
        }
        finally
        {
            clock.Controller!.Remove();
            GradientAnimationClockTests.PumpAnimationTick();
        }

        Require(brush.Color == Colors.Red, "Removing Color timing must restore the base paint value.");
    }

    /// <summary>Raises a descriptive failure when an ownership or animation invariant does not hold.</summary>
    /// <param name="condition">The required invariant.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Records event callbacks in mutable probe state rather than a captured local counter.</summary>
    private sealed class ChangeProbe
    {
        /// <summary>Gets the number of observed graph changes.</summary>
        internal int Count { get; private set; }

        /// <summary>Starts a new event observation interval.</summary>
        internal void Reset() => Count = 0;

        /// <summary>Records one committed graph change.</summary>
        /// <param name="sender">The changed resource.</param>
        /// <param name="args">The change notification.</param>
        internal void OnChanged(object? sender, EventArgs args) => Count++;
    }
}
