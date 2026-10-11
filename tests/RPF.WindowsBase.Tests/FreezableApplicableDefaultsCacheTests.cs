// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that the defaults a frozen object captures follow registrations and overrides made after an earlier freeze of its type.</summary>
public sealed class FreezableApplicableDefaultsCacheTests
{
    /// <summary>The registered default of the probe property.</summary>
    private const int RegisteredDefault = 1;

    /// <summary>The default that the later override supplies.</summary>
    private const int OverriddenDefault = 2;

    /// <summary>The default of the attached property registered after the first freeze.</summary>
    private const int LateDefault = 7;

    /// <summary>A frozen object of a type frozen before reads a default overridden in between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AMetadataOverrideAfterAFreezeReachesTheNextFrozenObject()
    {
        var first = new OverriddenProbe();
        first.Freeze();
        await Assert.That(first.GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(RegisteredDefault);

        ProbeFreezable.ValueProperty.OverrideMetadata(typeof(OverriddenProbe), new(OverriddenDefault));
        var second = new OverriddenProbe();
        second.Freeze();

        await Assert.That(second.GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(OverriddenDefault);
        await Assert.That(new OverriddenProbe().GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(OverriddenDefault);
    }

    /// <summary>A frozen object of a type frozen before reads the default of a property registered in between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APropertyRegisteredAfterAFreezeReachesTheNextFrozenObject()
    {
        var first = new LateRegistrationProbe();
        first.Freeze();
        var late = DependencyProperty.RegisterAttached("Late", typeof(int), typeof(LateRegistrationProbe), new(LateDefault));
        var second = new LateRegistrationProbe();
        second.Freeze();

        await Assert.That(second.GetValue(late)).IsEqualTo(LateDefault);
        await Assert.That(second.GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(RegisteredDefault);
    }

    /// <summary>Frozen objects of one type keep independent local values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenObjectsOfOneTypeKeepTheirOwnValues()
    {
        var first = new ProbeFreezable();
        first.SetValue(ProbeFreezable.ValueProperty, OverriddenDefault);
        first.Freeze();
        var second = new ProbeFreezable();
        second.Freeze();

        await Assert.That(first.GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(OverriddenDefault);
        await Assert.That(second.GetValue(ProbeFreezable.ValueProperty)).IsEqualTo(RegisteredDefault);
    }

    /// <summary>A freezable with one integer property.</summary>
    private class ProbeFreezable : Freezable
    {
        /// <summary>Identifies the probe property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(ProbeFreezable),
            new(RegisteredDefault));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeFreezable();
    }

    /// <summary>A derived freezable whose default is overridden after its first freeze.</summary>
    private sealed class OverriddenProbe : ProbeFreezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new OverriddenProbe();
    }

    /// <summary>A derived freezable that owns a property registered after its first freeze.</summary>
    private sealed class LateRegistrationProbe : ProbeFreezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new LateRegistrationProbe();
    }
}
